using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// TokenSimilarityDetector — detekuje "community" tokens s overlapping buyers.
///
/// Use case: "Token A pumpl, jeho buyers teď kupují Token B" = follow-the-money signal.
///
/// Algoritmus:
///  1. Filter tokens — jen V3 PASS (≥5) za posledních 7 dnů (relevant pool, ne stale)
///  2. Pro každý token: distinct buyers (buy txs)
///  3. Pro každou pair (A, B): shared = |buyers(A) ∩ buyers(B)|, union = |∪|
///  4. Jaccard = shared / union
///  5. Filter pairs s shared >= 3 AND jaccard >= 0.05 (not pure noise)
///  6. Cross-reference s V4 outcomes pro Pump signal
///  7. Bulk upsert
///
/// Periodic 60 min — community discovery není urgent.
/// Complexity: O(N²) per token pair × ~few hundred relevant tokens.
/// </summary>
public sealed class TokenSimilarityDetector : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(60);
    private static readonly TimeSpan TokenRecency = TimeSpan.FromDays(7);
    /// <summary>Phase E: buyer set se počítá z trades v tomto okně — aktuální narrative shift, ne historie.</summary>
    private static readonly TimeSpan BuyerWindow = TimeSpan.FromHours(24);
    private const int MinV3Score = 5;
    private const int MinSharedBuyers = 3;     // skip random overlap
    private const decimal MinJaccard = 0.05m;  // 5% overlap minimum
    private const int MinBuyersPerToken = 3;
    private const int MaxBuyersPerToken = 500;
    private const int BatchSize = 5000;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TokenSimilarityDetector> _logger;

    public TokenSimilarityDetector(IServiceScopeFactory scopeFactory, ILogger<TokenSimilarityDetector> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("TokenSimilarityDetector starting, tick={Min}min", TickInterval.TotalMinutes);

        try { await Task.Delay(TimeSpan.FromMinutes(4), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await DetectAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "TokenSimilarityDetector tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task DetectAsync(CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var repo = scope.ServiceProvider.GetRequiredService<Application.Interfaces.ITokenSimilarityRepository>();

        // 1) Filter relevant tokens — V3 PASS, recent.
        var cutoff = DateTime.UtcNow - TokenRecency;
        var relevantMints = await db.V3HoldersChecks
            .Where(c => c.Score >= MinV3Score && c.CheckedAtUtc >= cutoff)
            .Select(c => c.Mint)
            .Distinct()
            .ToListAsync(ct);

        if (relevantMints.Count < 2)
        {
            _logger.LogInformation("TokenSimilarityDetector: {Count} relevant tokens (need >= 2)", relevantMints.Count);
            return;
        }

        // 2) Get V4 outcomes pro pump signal annotation.
        var outcomes = await db.V4VelocityChecks
            .Where(c => relevantMints.Contains(c.Mint) && c.OutcomeStatus1h > 0)
            .GroupBy(c => c.Mint)
            .Select(g => new { Mint = g.Key, Outcome = g.Min(c => c.OutcomeStatus1h) })
            .ToDictionaryAsync(x => x.Mint, x => x.Outcome, ct);

        // 3) Per-token buyer set — Phase E: sliding window 24h místo all-time.
        // Důvod: similarity má reflektovat aktuální narrative shift (kdo teď kupuje
        // co teď), ne kdo kupoval před měsícem. Time decay přes window cutoff.
        var buyerCutoff = DateTime.UtcNow - BuyerWindow;
        var tokenBuyerSet = new Dictionary<string, HashSet<string>>();
        foreach (var mint in relevantMints)
        {
            var buyers = await db.TokenTrades
                .Where(t => t.Mint == mint && t.TxType == "buy" && t.ReceivedAtUtc >= buyerCutoff)
                .Select(t => t.TraderPublicKey)
                .Distinct()
                .ToListAsync(ct);

            if (buyers.Count < MinBuyersPerToken || buyers.Count > MaxBuyersPerToken) continue;
            tokenBuyerSet[mint] = new HashSet<string>(buyers);
        }

        if (tokenBuyerSet.Count < 2)
        {
            _logger.LogInformation("TokenSimilarityDetector: {Count} tokens s buyers v rozmezí, skip", tokenBuyerSet.Count);
            return;
        }

        // 4) Pairwise overlap calculation.
        var sortedMints = tokenBuyerSet.Keys.OrderBy(m => m, StringComparer.Ordinal).ToList();
        var edges = new List<TokenSimilarityEdgeEntity>();
        var now = DateTime.UtcNow;

        for (int i = 0; i < sortedMints.Count; i++)
        {
            var a = sortedMints[i];
            var setA = tokenBuyerSet[a];

            for (int j = i + 1; j < sortedMints.Count; j++)
            {
                var b = sortedMints[j];
                var setB = tokenBuyerSet[b];

                // Shared buyers (intersect).
                var shared = setA.Count(buyer => setB.Contains(buyer));
                if (shared < MinSharedBuyers) continue;

                var union = setA.Count + setB.Count - shared;
                var jaccard = union > 0 ? Math.Round((decimal)shared / union, 4) : 0m;
                if (jaccard < MinJaccard) continue;

                outcomes.TryGetValue(a, out var outA);
                outcomes.TryGetValue(b, out var outB);

                edges.Add(new TokenSimilarityEdgeEntity
                {
                    TokenA = a,
                    TokenB = b,
                    SharedBuyersCount = shared,
                    UnionBuyersCount = union,
                    JaccardSimilarity = jaccard,
                    TokenAOutcome = outA,
                    TokenBOutcome = outB,
                    LastUpdatedAtUtc = now
                });
            }
        }

        if (edges.Count == 0)
        {
            _logger.LogInformation("TokenSimilarityDetector: 0 meaningful pairs (shared >= {Min}, jaccard >= {Jac:0.00})",
                MinSharedBuyers, MinJaccard);
            return;
        }

        // 5) Bulk upsert chunked.
        var totalUpserted = 0;
        for (int i = 0; i < edges.Count; i += BatchSize)
        {
            var batch = edges.Skip(i).Take(BatchSize).ToList();
            await repo.UpsertBatchAsync(batch, ct);
            totalUpserted += batch.Count;
        }

        sw.Stop();

        var topEdge = edges.OrderByDescending(e => e.JaccardSimilarity).First();
        var pumpRelated = edges.Count(e => e.TokenAOutcome == 1 || e.TokenBOutcome == 1);

        _logger.LogInformation(
            "TokenSimilarityDetector done: {Tokens} tokens analyzed, {Edges} similarity pairs ({PumpRel} pump-related). Top jaccard={Top:0.000} ({Sa}<>{Sb} {Sh} shared), dur={Dur}ms",
            tokenBuyerSet.Count, totalUpserted, pumpRelated,
            topEdge.JaccardSimilarity, ShortAddr(topEdge.TokenA), ShortAddr(topEdge.TokenB), topEdge.SharedBuyersCount,
            sw.ElapsedMilliseconds);
    }

    private static string ShortAddr(string a) => a.Length > 8 ? a[..4] + "…" + a[^4..] : a;
}
