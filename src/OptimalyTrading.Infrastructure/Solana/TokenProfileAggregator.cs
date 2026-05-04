using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// TokenProfileAggregator — periodicky agreguje VŠECHNY signaly per token do
/// master TokenProfile entity. 1 row per mint, ne 5 separátních phase tables.
///
/// Inputs:
///  - pump_portal_create_events (creator, name, symbol)
///  - v1_security_checks (latest)
///  - v2_dev_wallet_checks (latest)
///  - v3_holders_checks (latest + identity counts)
///  - v4_velocity_checks (latest + outcomes aggregate)
///  - v5_smart_money_checks (latest)
///  - wallet_co_buyer_edges (cluster members co kupili)
///  - token_similarity_edges (similar tokens, pump-related)
///
/// Output: TokenProfileEntity per mint s FinalScore 0-100 + Status (Skip/Watch/Signal).
///
/// Tick 5 min — fast enough pro reasonably-fresh master view.
/// </summary>
public sealed class TokenProfileAggregator : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(5);
    private const int BatchSize = 100;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TokenProfileAggregator> _logger;

    public TokenProfileAggregator(IServiceScopeFactory scopeFactory, ILogger<TokenProfileAggregator> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("TokenProfileAggregator starting, tick={Min}min", TickInterval.TotalMinutes);

        try { await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await AggregateAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "TokenProfileAggregator tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task AggregateAsync(CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var profileRepo = scope.ServiceProvider.GetRequiredService<Application.Interfaces.ITokenProfileRepository>();

        // 1) Filter recent tokens — last 24h V1 PASS (skip stale).
        var cutoff = DateTime.UtcNow.AddHours(-24);
        var v1Recent = await db.V1SecurityChecks
            .Where(c => c.CheckedAtUtc >= cutoff && c.PassedV1)
            .GroupBy(c => c.Mint)
            .Select(g => new
            {
                Mint = g.Key,
                Latest = g.OrderByDescending(c => c.CheckedAtUtc).FirstOrDefault()
            })
            .ToListAsync(ct);

        if (v1Recent.Count == 0) return;

        // 2) Get pump portal creator info for each mint.
        var mints = v1Recent.Select(x => x.Mint).ToList();
        var creators = await db.PumpPortalCreateEvents
            .Where(e => mints.Contains(e.Mint))
            .GroupBy(e => e.Mint)
            .Select(g => new
            {
                Mint = g.Key,
                DevWallet = g.First().TraderPublicKey,
                Symbol = g.First().Symbol,
                Name = g.First().Name,
                FirstSeen = g.Min(e => e.ReceivedAtUtc)
            })
            .ToDictionaryAsync(x => x.Mint, x => x, ct);

        // 3) Latest V2 per mint.
        var v2Map = await db.V2DevWalletChecks
            .Where(c => mints.Contains(c.Mint))
            .GroupBy(c => c.Mint)
            .Select(g => g.OrderByDescending(c => c.CheckedAtUtc).First())
            .ToDictionaryAsync(c => c.Mint, c => c, ct);

        // 4) Latest V3 per mint (s identity counts already in entity from Phase B).
        var v3Map = await db.V3HoldersChecks
            .Where(c => mints.Contains(c.Mint))
            .GroupBy(c => c.Mint)
            .Select(g => g.OrderByDescending(c => c.CheckedAtUtc).First())
            .ToDictionaryAsync(c => c.Mint, c => c, ct);

        // 5) Latest V4 per mint + outcome aggregates.
        var v4Map = await db.V4VelocityChecks
            .Where(c => mints.Contains(c.Mint))
            .GroupBy(c => c.Mint)
            .Select(g => g.OrderByDescending(c => c.CheckedAtUtc).First())
            .ToDictionaryAsync(c => c.Mint, c => c, ct);

        var v4Outcomes = await db.V4VelocityChecks
            .Where(c => mints.Contains(c.Mint) && c.OutcomeStatus1h > 0)
            .GroupBy(c => c.Mint)
            .Select(g => new
            {
                Mint = g.Key,
                PumpCount = g.Count(c => c.OutcomeStatus1h == 1),
                DumpCount = g.Count(c => c.OutcomeStatus1h == 3)
            })
            .ToDictionaryAsync(x => x.Mint, x => x, ct);

        // 6) Latest V5 per mint.
        var v5Map = await db.V5SmartMoneyChecks
            .Where(c => mints.Contains(c.Mint))
            .GroupBy(c => c.Mint)
            .Select(g => g.OrderByDescending(c => c.CheckedAtUtc).First())
            .ToDictionaryAsync(c => c.Mint, c => c, ct);

        // 6b) Latest V6 Social per mint (Phase 6).
        var v6Map = await db.V6SocialChecks
            .Where(c => mints.Contains(c.Mint))
            .GroupBy(c => c.Mint)
            .Select(g => g.OrderByDescending(c => c.CheckedAtUtc).First())
            .ToDictionaryAsync(c => c.Mint, c => c, ct);

        // 7) Cluster members signal — kolik buyers tokenu jsou v cluster (aspoň 1 edge ≥ 3 shared).
        var clusterMembers = await db.WalletCoBuyerEdges
            .Where(e => e.SharedTokensCount >= 3)
            .Select(e => new[] { e.WalletA, e.WalletB })
            .ToListAsync(ct);
        var clusterMemberSet = clusterMembers.SelectMany(a => a).ToHashSet();

        var clusterCountByMint = new Dictionary<string, int>();
        foreach (var mint in mints)
        {
            var buyers = await db.TokenTrades
                .Where(t => t.Mint == mint && t.TxType == "buy")
                .Select(t => t.TraderPublicKey)
                .Distinct()
                .ToListAsync(ct);
            var inCluster = buyers.Count(b => clusterMemberSet.Contains(b));
            clusterCountByMint[mint] = inCluster;
        }

        // 8) Similarity counts per mint.
        var similarTotals = await db.TokenSimilarityEdges
            .Where(e => mints.Contains(e.TokenA) || mints.Contains(e.TokenB))
            .ToListAsync(ct);
        var similarCountByMint = new Dictionary<string, (int total, int pumpRelated)>();
        foreach (var mint in mints)
        {
            var edges = similarTotals.Where(e => e.TokenA == mint || e.TokenB == mint).ToList();
            var total = edges.Count;
            var pumpRel = edges.Count(e =>
                (e.TokenA == mint ? e.TokenBOutcome : e.TokenAOutcome) == 1);
            similarCountByMint[mint] = (total, pumpRel);
        }

        // 9) Build profiles.
        var now = DateTime.UtcNow;
        var profiles = new List<TokenProfileEntity>(v1Recent.Count);

        foreach (var v1 in v1Recent)
        {
            if (v1.Latest == null) continue;

            creators.TryGetValue(v1.Mint, out var creator);
            v2Map.TryGetValue(v1.Mint, out var v2);
            v3Map.TryGetValue(v1.Mint, out var v3);
            v4Map.TryGetValue(v1.Mint, out var v4);
            v4Outcomes.TryGetValue(v1.Mint, out var v4Out);
            v5Map.TryGetValue(v1.Mint, out var v5);
            v6Map.TryGetValue(v1.Mint, out var v6);
            clusterCountByMint.TryGetValue(v1.Mint, out var clusterCount);
            similarCountByMint.TryGetValue(v1.Mint, out var similar);

            var pf = new TokenProfileEntity
            {
                Mint = v1.Mint,
                DevWallet = creator?.DevWallet ?? "",
                Symbol = creator?.Symbol ?? "",
                Name = creator?.Name ?? "",
                FirstSeenAtUtc = creator?.FirstSeen ?? now,
                LastUpdatedAtUtc = now,
                PassedV1 = v1.Latest.PassedV1,
                V1FailReasons = v1.Latest.FailReasons,
                IsToken2022 = v1.Latest.IsToken2022,
                V2Score = v2?.Score ?? 0,
                V2FailReasons = v2?.FailReasons ?? 0,
                V3Score = v3?.Score ?? 0,
                V3FailReasons = v3?.FailReasons ?? 0,
                Top10ConcentrationPct = v3?.Top10ConcentrationPct ?? 0m,
                DevHoldingPct = v3?.DevHoldingPct ?? 0m,
                BondingCurvePct = v3?.BondingCurvePct ?? 0m,
                V4Score = v4?.Score ?? 0,
                V4Signal = v4?.Signal ?? 0,
                V4TradeCount5m = v4?.TradeCount5m ?? 0,
                V4BuySellRatio = v4?.BuySellRatio5m ?? 0m,
                V4MarketCapSol = v4?.MarketCapSolAtCheck ?? 0m,
                V4SmartBuyers = v4?.SmartBuyersCount5m ?? 0,
                V4SniperBuyers = v4?.SniperBuyersCount5m ?? 0,
                V4DeveloperBuyers = v4?.DeveloperBuyersCount5m ?? 0,
                V4PumpOutcomes = v4Out?.PumpCount ?? 0,
                V4DumpOutcomes = v4Out?.DumpCount ?? 0,
                V5Score = v5?.Score ?? 0,
                V5TotalSmartBuyers = v5?.TotalSmartBuyers ?? 0,
                V6Score = v6?.Score ?? 0,
                V6Signal = v6?.Signal ?? 0,
                V6HasTwitter = !string.IsNullOrEmpty(v6?.TwitterUrl),
                V6HasTelegram = !string.IsNullOrEmpty(v6?.TelegramUrl),
                V6HasWebsite = !string.IsNullOrEmpty(v6?.WebsiteUrl),
                V6Volume24hUsd = v6?.Volume24hUsd,
                ClusterMembersBought = clusterCount,
                SimilarTokensCount = similar.total,
                SimilarPumpedTokensCount = similar.pumpRelated
            };

            (pf.FinalScore, pf.Status, pf.Summary) = ComputeFinalScore(pf);

            profiles.Add(pf);
        }

        // 10) Bulk upsert chunked.
        var totalUpserted = 0;
        for (int i = 0; i < profiles.Count; i += BatchSize)
        {
            var batch = profiles.Skip(i).Take(BatchSize).ToList();
            await profileRepo.UpsertBatchAsync(batch, ct);
            totalUpserted += batch.Count;
        }

        sw.Stop();

        var statuses = profiles.GroupBy(p => p.Status).ToDictionary(g => g.Key, g => g.Count());
        var topProfile = profiles.OrderByDescending(p => p.FinalScore).FirstOrDefault();

        _logger.LogInformation(
            "TokenProfileAggregator done: {Total} profiles ({Skip} skip, {Watch} watch, {Signal} signal), top={Mint} score={Score}, dur={Dur}ms",
            totalUpserted,
            statuses.GetValueOrDefault((int)TokenProfileStatus.Skip),
            statuses.GetValueOrDefault((int)TokenProfileStatus.Watch),
            statuses.GetValueOrDefault((int)TokenProfileStatus.Signal),
            ShortMint(topProfile?.Mint ?? ""), topProfile?.FinalScore ?? 0,
            sw.ElapsedMilliseconds);
    }

    /// <summary>
    /// Final score 0-100 + Status. V1 PASS = gate (0 = Skip).
    /// Vážený mix: V2 15%, V3 20%, V4 30%, V5 20%, network 15%.
    /// </summary>
    internal static (int finalScore, int status, string? summary) ComputeFinalScore(TokenProfileEntity p)
    {
        if (!p.PassedV1) return (0, (int)TokenProfileStatus.Skip, "V1 fail (security)");

        // Component scores 0-10 → normalize to 0-100 weighted.
        var v2Pct = p.V2Score * 10;       // 0-100
        var v3Pct = p.V3Score * 10;
        var v4Pct = p.V4Score * 10;
        var v5Pct = p.V5Score * 10;
        var v6Pct = p.V6Score * 10;       // Phase 6 social

        // Network signal 0-100 — kombinace cluster + similarity.
        int networkPct = 0;
        if (p.ClusterMembersBought >= 3) networkPct += 50;     // 3+ cluster members buying = signal
        else if (p.ClusterMembersBought >= 1) networkPct += 25;
        if (p.SimilarPumpedTokensCount >= 1) networkPct += 50; // follow-the-money
        networkPct = Math.Min(100, networkPct);

        // Weighted final (V6 Social = 10%, ostatní rebalancováno).
        var weighted =
            0.15m * v2Pct +
            0.20m * v3Pct +
            0.25m * v4Pct +
            0.15m * v5Pct +
            0.10m * v6Pct +
            0.15m * networkPct;

        var final = (int)Math.Round(weighted);

        // Hard penalties (rug indicators).
        if (p.V3DeveloperSubWallets > 0) final -= 20;  // sneaky preload
        if (p.V4DeveloperBuyers > 0) final -= 15;       // dev pumping vlastní
        if (p.V4DumpOutcomes > 0 && p.V4PumpOutcomes == 0) final -= 10;  // history of dumps, no pumps

        // Hard bonuses.
        if (p.V4PumpOutcomes >= 2) final += 10;         // proven pumping pattern

        final = Math.Clamp(final, 0, 100);

        var status = final >= 60 ? TokenProfileStatus.Signal
                   : final >= 30 ? TokenProfileStatus.Watch
                   : TokenProfileStatus.Skip;

        var summary = BuildSummary(p, final);
        return (final, (int)status, summary);
    }

    private static string BuildSummary(TokenProfileEntity p, int final)
    {
        var parts = new List<string>();
        if (p.V4PumpOutcomes >= 2) parts.Add($"pump x{p.V4PumpOutcomes}");
        if (p.V6Score >= 6) parts.Add($"social ({p.V6Score})");
        if (p.V5TotalSmartBuyers >= 3) parts.Add($"smart cluster ({p.V5TotalSmartBuyers})");
        if (p.V4SmartBuyers >= 2) parts.Add($"v4 smart ({p.V4SmartBuyers})");
        if (p.SimilarPumpedTokensCount > 0) parts.Add($"follows {p.SimilarPumpedTokensCount} pump");
        if (p.ClusterMembersBought >= 3) parts.Add($"cluster ({p.ClusterMembersBought})");
        if (p.V3DeveloperSubWallets > 0) parts.Add($"⚠ devSubWallet ({p.V3DeveloperSubWallets})");
        if (p.V4DeveloperBuyers > 0) parts.Add("⚠ dev buying");
        if (p.V4DumpOutcomes > 0) parts.Add($"dump x{p.V4DumpOutcomes}");
        return parts.Count > 0 ? string.Join(", ", parts) : null!;
    }

    private static string ShortMint(string m) => m.Length > 8 ? m[..4] + "…" + m[^4..] : m;
}
