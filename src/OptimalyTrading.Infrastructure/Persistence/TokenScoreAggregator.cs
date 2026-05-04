using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;

namespace OptimalyTrading.Infrastructure.Persistence;

/// <summary>
/// Aggregator přes 3 phase tabulky. Vrátí poslední check per fáze v 1 query (pres CTE).
/// Použito pro Phase 7 buy decision + UI per-token detail view.
/// </summary>
public sealed class TokenScoreAggregator : ITokenScoreAggregator
{
    private readonly TradingDbContext _db;

    public TokenScoreAggregator(TradingDbContext db)
    {
        _db = db;
    }

    public async Task<TokenScoreSheet?> GetScoreSheetAsync(string mint, CancellationToken ct = default)
    {
        // Per fáze: získat NEJNOVĚJŠÍ check pro daný mint.
        var v1 = await _db.V1SecurityChecks
            .Where(x => x.Mint == mint)
            .OrderByDescending(x => x.CheckedAtUtc)
            .Select(x => new { x.PassedV1, x.FailReasons, x.CheckedAtUtc })
            .FirstOrDefaultAsync(ct);

        var v2 = await _db.V2DevWalletChecks
            .Where(x => x.Mint == mint)
            .OrderByDescending(x => x.CheckedAtUtc)
            .Select(x => new { x.Score, x.FailReasons, x.CheckedAtUtc, x.DevWallet })
            .FirstOrDefaultAsync(ct);

        var v3 = await _db.V3HoldersChecks
            .Where(x => x.Mint == mint)
            .OrderByDescending(x => x.CheckedAtUtc)
            .Select(x => new { x.Score, x.FailReasons, x.CheckedAtUtc, x.DevWallet })
            .FirstOrDefaultAsync(ct);

        if (v1 == null && v2 == null && v3 == null) return null;

        var devWallet = v2?.DevWallet ?? v3?.DevWallet;

        return new TokenScoreSheet(
            Mint: mint,
            DevWallet: devWallet,
            V1Passed: v1?.PassedV1,
            V1FailReasons: v1?.FailReasons,
            V2Score: v2?.Score,
            V2FailReasons: v2?.FailReasons,
            V3Score: v3?.Score,
            V3FailReasons: v3?.FailReasons,
            V1CheckedAtUtc: v1?.CheckedAtUtc,
            V2CheckedAtUtc: v2?.CheckedAtUtc,
            V3CheckedAtUtc: v3?.CheckedAtUtc
        );
    }

    /// <summary>
    /// Batch query: 3 single queries (1 per phase) s WHERE Mint IN (...) + client-side groupby.
    /// Pro 100 mints = 3 round-trips (vs single GetScoreSheetAsync 100x = 300 round-trips).
    /// Fetch all matching → group by mint → take latest. Postgres ✅, InMemory ✅.
    /// </summary>
    public async Task<IReadOnlyDictionary<string, TokenScoreSheet>> GetScoreSheetsBatchAsync(IReadOnlyList<string> mints, CancellationToken ct = default)
    {
        if (mints.Count == 0) return new Dictionary<string, TokenScoreSheet>();

        // Per-fáze: fetch records pro všechny mints, groupby + take latest v memory.
        // Acceptable pro reasonable batch sizes (100-1000 mints × ~10 checks each = 1000-10000 records).
        var v1All = await _db.V1SecurityChecks
            .Where(x => mints.Contains(x.Mint))
            .Select(x => new { x.Mint, x.PassedV1, x.FailReasons, x.CheckedAtUtc })
            .ToListAsync(ct);
        var v1Map = v1All
            .GroupBy(x => x.Mint)
            .Select(g => g.OrderByDescending(x => x.CheckedAtUtc).First())
            .ToDictionary(x => x.Mint);

        var v2All = await _db.V2DevWalletChecks
            .Where(x => mints.Contains(x.Mint))
            .Select(x => new { x.Mint, x.Score, x.FailReasons, x.CheckedAtUtc, x.DevWallet })
            .ToListAsync(ct);
        var v2Map = v2All
            .GroupBy(x => x.Mint)
            .Select(g => g.OrderByDescending(x => x.CheckedAtUtc).First())
            .ToDictionary(x => x.Mint);

        var v3All = await _db.V3HoldersChecks
            .Where(x => mints.Contains(x.Mint))
            .Select(x => new { x.Mint, x.Score, x.FailReasons, x.CheckedAtUtc, x.DevWallet })
            .ToListAsync(ct);
        var v3Map = v3All
            .GroupBy(x => x.Mint)
            .Select(g => g.OrderByDescending(x => x.CheckedAtUtc).First())
            .ToDictionary(x => x.Mint);

        var result = new Dictionary<string, TokenScoreSheet>();
        foreach (var mint in mints)
        {
            v1Map.TryGetValue(mint, out var v1);
            v2Map.TryGetValue(mint, out var v2);
            v3Map.TryGetValue(mint, out var v3);

            if (v1 == null && v2 == null && v3 == null) continue;

            result[mint] = new TokenScoreSheet(
                Mint: mint,
                DevWallet: v2?.DevWallet ?? v3?.DevWallet,
                V1Passed: v1?.PassedV1,
                V1FailReasons: v1?.FailReasons,
                V2Score: v2?.Score,
                V2FailReasons: v2?.FailReasons,
                V3Score: v3?.Score,
                V3FailReasons: v3?.FailReasons,
                V1CheckedAtUtc: v1?.CheckedAtUtc,
                V2CheckedAtUtc: v2?.CheckedAtUtc,
                V3CheckedAtUtc: v3?.CheckedAtUtc
            );
        }
        return result;
    }
}
