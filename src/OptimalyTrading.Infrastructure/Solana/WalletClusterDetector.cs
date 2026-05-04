using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// WalletClusterDetector — detekuje organized groups (smart clusters / wash trading rings).
///
/// Algorithm:
///  1. Pro každý token: distinct buyers
///  2. Pro každý buyer pair (A, B): increment shared_count v co-buyer edge
///  3. Cross-reference s V4 outcomes — kolik shared tokenů byly Pump
///  4. Filter edges s shared_count >= 2 (skip random overlap)
///
/// Output: wallet_co_buyer_edges table = graph adjacency list.
///
/// Použití:
/// - Phase 5 V5 score: pokud token má 5+ buyers ze stejného cluster → strong signal
/// - Rug ring detection: edges mezi Developers + same overlap = coordinated rug
/// - Smart cluster discovery: edges s vysokým winning ratio = collaborating traders
///
/// Periodic 60 min tick — cluster discovery není urgent (akumuluje se postupně).
/// </summary>
public sealed class WalletClusterDetector : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(60);
    private const int MinSharedTokens = 2;       // skip random overlap (1 token = noise)
    private const int MinBuyersPerToken = 2;     // skip tokens s 1 buyer
    private const int MaxBuyersPerToken = 200;   // skip extreme broadcasts (>200 buyers = mainstream)
    private const int BatchSize = 5000;          // upsert chunks

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WalletClusterDetector> _logger;

    public WalletClusterDetector(IServiceScopeFactory scopeFactory, ILogger<WalletClusterDetector> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("WalletClusterDetector starting, tick={Min}min, MinSharedTokens={Min}",
            TickInterval.TotalMinutes, MinSharedTokens);

        try { await Task.Delay(TimeSpan.FromMinutes(3), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await DetectAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "WalletClusterDetector tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task DetectAsync(CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var repo = scope.ServiceProvider.GetRequiredService<Application.Interfaces.IWalletCoBuyerRepository>();

        // 1) Get V4 winners (Pump outcomes) pro winning pair detection.
        var pumpMints = await db.V4VelocityChecks
            .Where(c => c.OutcomeStatus1h == 1)  // Pump
            .Select(c => c.Mint)
            .Distinct()
            .ToListAsync(ct);
        var pumpSet = pumpMints.ToHashSet();

        // 2) Per-token distinct buyers map (cap pro skip noise).
        var tokenBuyerSet = new Dictionary<string, HashSet<string>>();
        var tokens = await db.TokenTrades
            .Where(t => t.TxType == "buy")
            .Select(t => t.Mint)
            .Distinct()
            .ToListAsync(ct);

        foreach (var mint in tokens)
        {
            var buyers = await db.TokenTrades
                .Where(t => t.Mint == mint && t.TxType == "buy")
                .Select(t => t.TraderPublicKey)
                .Distinct()
                .ToListAsync(ct);

            if (buyers.Count < MinBuyersPerToken || buyers.Count > MaxBuyersPerToken) continue;
            tokenBuyerSet[mint] = new HashSet<string>(buyers);
        }

        // 3) For each token, increment shared count + winning count for each pair.
        // Pair key = (A, B) sorted alphabetically (deterministic).
        var pairCounts = new Dictionary<(string A, string B), (int shared, int winning)>();

        foreach (var (mint, buyers) in tokenBuyerSet)
        {
            var isPump = pumpSet.Contains(mint);
            var sortedBuyers = buyers.OrderBy(b => b, StringComparer.Ordinal).ToList();

            for (int i = 0; i < sortedBuyers.Count; i++)
            {
                for (int j = i + 1; j < sortedBuyers.Count; j++)
                {
                    var key = (sortedBuyers[i], sortedBuyers[j]);
                    pairCounts.TryGetValue(key, out var counts);
                    pairCounts[key] = (counts.shared + 1, counts.winning + (isPump ? 1 : 0));
                }
            }
        }

        // 4) Filter meaningful pairs (shared >= 2).
        var meaningfulPairs = pairCounts
            .Where(p => p.Value.shared >= MinSharedTokens)
            .ToList();

        if (meaningfulPairs.Count == 0)
        {
            _logger.LogInformation("WalletClusterDetector: 0 meaningful pairs (need >= {Min} shared tokens)", MinSharedTokens);
            return;
        }

        var now = DateTime.UtcNow;
        var entities = meaningfulPairs.Select(p => new WalletCoBuyerEdgeEntity
        {
            WalletA = p.Key.A,
            WalletB = p.Key.B,
            SharedTokensCount = p.Value.shared,
            SharedWinningTokensCount = p.Value.winning,
            LastUpdatedAtUtc = now
        }).ToList();

        // 5) Bulk upsert (chunked, kvůli IN clause limit).
        var totalUpserted = 0;
        for (int i = 0; i < entities.Count; i += BatchSize)
        {
            var batch = entities.Skip(i).Take(BatchSize).ToList();
            await repo.UpsertBatchAsync(batch, ct);
            totalUpserted += batch.Count;
        }

        sw.Stop();

        var topShared = entities.OrderByDescending(e => e.SharedTokensCount).First();
        var topWinning = entities.OrderByDescending(e => e.SharedWinningTokensCount).FirstOrDefault();

        _logger.LogInformation(
            "WalletClusterDetector done: {Total} edges (top shared: {SA}<>{SB}={S} tokens; top winning: {WA}<>{WB}={W}/{Sw} wins), dur={Dur}ms",
            totalUpserted,
            ShortAddr(topShared.WalletA), ShortAddr(topShared.WalletB), topShared.SharedTokensCount,
            ShortAddr(topWinning?.WalletA ?? ""), ShortAddr(topWinning?.WalletB ?? ""),
            topWinning?.SharedWinningTokensCount ?? 0, topWinning?.SharedTokensCount ?? 0,
            sw.ElapsedMilliseconds);
    }

    private static string ShortAddr(string a) => a.Length > 8 ? a[..4] + "…" + a[^4..] : a;
}
