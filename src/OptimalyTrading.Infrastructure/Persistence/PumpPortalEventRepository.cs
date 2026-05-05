using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class PumpPortalEventRepository : IPumpPortalEventRepository
{
    private readonly TradingDbContext _db;

    public PumpPortalEventRepository(TradingDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Insert s ON CONFLICT DO NOTHING. Pokud signature už existuje (např. po reconnectu),
    /// silently ignore — žádný exception spam v logu.
    /// </summary>
    public async Task AddAsync(PumpPortalCreateEventEntity entity, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO pump_portal_create_events
                ("ReceivedAtUtc", "Signature", "Mint", "TraderPublicKey", "TxType",
                 "InitialBuy", "SolAmount", "BondingCurveKey",
                 "VTokensInBondingCurve", "VSolInBondingCurve", "MarketCapSol",
                 "Name", "Symbol", "Uri", "IsMayhemMode", "Pool", "RawJson", "SchemaVersion")
            VALUES
                ({0}, {1}, {2}, {3}, {4},
                 {5}, {6}, {7},
                 {8}, {9}, {10},
                 {11}, {12}, {13}, {14}, {15}, {16}::jsonb, {17})
            ON CONFLICT ("Signature", "ReceivedAtUtc") DO NOTHING;
            """;

        await _db.Database.ExecuteSqlRawAsync(sql, new object[]
        {
            entity.ReceivedAtUtc, entity.Signature, entity.Mint, entity.TraderPublicKey, entity.TxType,
            entity.InitialBuy, entity.SolAmount, entity.BondingCurveKey,
            entity.VTokensInBondingCurve, entity.VSolInBondingCurve, entity.MarketCapSol,
            entity.Name, entity.Symbol, entity.Uri, entity.IsMayhemMode, entity.Pool, entity.RawJson, entity.SchemaVersion
        }, ct);
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.PumpPortalCreateEvents.CountAsync(ct);

    public Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        _db.PumpPortalCreateEvents.CountAsync(e => e.ReceivedAtUtc >= sinceUtc, ct);

    public Task<int> CountByDevWalletSinceAsync(string devWallet, DateTime sinceUtc, CancellationToken ct = default) =>
        _db.PumpPortalCreateEvents.CountAsync(e => e.TraderPublicKey == devWallet && e.ReceivedAtUtc >= sinceUtc, ct);

    public async Task<IReadOnlyDictionary<string, TrustedDevStats>> GetTrustedDevWalletsAsync(
        int minTokens,
        int minPumps,
        decimal minAvgPeakMultiplier,
        CancellationToken ct = default)
    {
        // Krok 1: distinct (dev, mint) — žádný .Distinct() per dev, projedeme in-memory.
        var distinctDevMints = await _db.PumpPortalCreateEvents
            .GroupBy(e => new { e.TraderPublicKey, e.Mint })
            .Select(g => new { Dev = g.Key.TraderPublicKey, Mint = g.Key.Mint })
            .ToListAsync(ct);

        // Filtr na devs s ≥ minTokens past mints.
        var devToMints = distinctDevMints
            .GroupBy(x => x.Dev)
            .Where(g => g.Count() >= minTokens && !string.IsNullOrEmpty(g.Key))
            .ToDictionary(g => g.Key, g => g.Select(x => x.Mint).ToList());

        if (devToMints.Count == 0) return new Dictionary<string, TrustedDevStats>();

        // Krok 2: V4 outcomes pro všechny relevantní mints (1 query, IN clause).
        var allMints = devToMints.Values.SelectMany(m => m).Distinct().ToList();
        var outcomes = await _db.V4VelocityChecks
            .Where(c => allMints.Contains(c.Mint) && c.OutcomeMcDeltaPct1h.HasValue)
            .GroupBy(c => c.Mint)
            .Select(g => new
            {
                Mint = g.Key,
                MaxDelta = g.Max(c => c.OutcomeMcDeltaPct1h!.Value),
                AnyPump = g.Any(c => c.OutcomeStatus1h == 1)
            })
            .ToDictionaryAsync(x => x.Mint, ct);

        // Krok 3: agregace per dev — pumpCount + avgPeak. Filtr na (≥minPumps, ≥minAvgPeak).
        var trusted = new Dictionary<string, TrustedDevStats>(StringComparer.Ordinal);
        foreach (var (dev, mints) in devToMints)
        {
            var devOutcomes = mints
                .Select(m => outcomes.TryGetValue(m, out var o) ? o : null)
                .Where(o => o != null)
                .ToList();

            if (devOutcomes.Count == 0) continue;

            var pumpCount = devOutcomes.Count(o => o!.AnyPump);
            var multipliers = devOutcomes.Select(o => 1m + o!.MaxDelta / 100m).ToList();
            var avgPeak = multipliers.Average();

            if (pumpCount >= minPumps && avgPeak >= minAvgPeakMultiplier)
            {
                trusted[dev] = new TrustedDevStats(mints.Count, pumpCount, avgPeak);
            }
        }

        return trusted;
    }

    public async Task<(int PastTokensCount, int PumpCount, decimal AvgPeakMultiplier)> GetDevHistoryAsync(
        string devWallet, string excludeMint, CancellationToken ct = default)
    {
        // Past tokens (distinct mints) tohoto dev walletu, vyloučit aktuální.
        var pastMints = await _db.PumpPortalCreateEvents
            .Where(e => e.TraderPublicKey == devWallet && e.Mint != excludeMint)
            .Select(e => e.Mint)
            .Distinct()
            .ToListAsync(ct);

        if (pastMints.Count == 0) return (0, 0, 0m);

        // V4 outcomes — peak multiplier per mint (max OutcomeMcDeltaPct1h, převod na multiplier).
        // Multiplier = 1 + delta/100. Pokud token udělal +500% → multi = 6×.
        var outcomes = await _db.V4VelocityChecks
            .Where(c => pastMints.Contains(c.Mint) && c.OutcomeMcDeltaPct1h.HasValue)
            .GroupBy(c => c.Mint)
            .Select(g => new
            {
                MaxDelta = g.Max(c => c.OutcomeMcDeltaPct1h!.Value),
                AnyPump = g.Any(c => c.OutcomeStatus1h == 1)
            })
            .ToListAsync(ct);

        if (outcomes.Count == 0) return (pastMints.Count, 0, 0m);

        var multipliers = outcomes.Select(o => 1m + o.MaxDelta / 100m).ToList();
        var avgPeak = multipliers.Average();
        var pumpCount = outcomes.Count(o => o.AnyPump);

        return (pastMints.Count, pumpCount, avgPeak);
    }
}
