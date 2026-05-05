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
        var narrativeService = scope.ServiceProvider.GetRequiredService<Application.Interfaces.INarrativeService>();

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

        // 6c) Reputation map (Trusted/Blacklisted) — pro buyer-based bonus/penalty.
        var reputationMap = await db.SmartWallets
            .Where(s => s.IsActive && (s.Reputation == 1 || s.Reputation == 3))
            .Select(s => new { s.Address, s.Reputation })
            .ToDictionaryAsync(s => s.Address, s => s.Reputation, ct);

        // 7) Cluster members signal — kolik buyers tokenu jsou v cluster (aspoň 1 edge ≥ 3 shared).
        var clusterMembers = await db.WalletCoBuyerEdges
            .Where(e => e.SharedTokensCount >= 3)
            .Select(e => new[] { e.WalletA, e.WalletB })
            .ToListAsync(ct);
        var clusterMemberSet = clusterMembers.SelectMany(a => a).ToHashSet();

        // Phase C: Per-wallet sum SharedWinningTokensCount (max přes všechny edges) — historical pump signal.
        var winHistoryByWallet = (await db.WalletCoBuyerEdges
                .Where(e => e.SharedWinningTokensCount > 0)
                .Select(e => new { e.WalletA, e.WalletB, e.SharedWinningTokensCount })
                .ToListAsync(ct))
            .SelectMany(e => new[]
            {
                new { Wallet = e.WalletA, Wins = e.SharedWinningTokensCount },
                new { Wallet = e.WalletB, Wins = e.SharedWinningTokensCount }
            })
            .GroupBy(x => x.Wallet)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Wins));

        var clusterCountByMint = new Dictionary<string, int>();
        var clusterPumpHistoryByMint = new Dictionary<string, int>();
        var trustedBuyersByMint = new Dictionary<string, int>();
        var blacklistedBuyersByMint = new Dictionary<string, int>();
        foreach (var mint in mints)
        {
            var buyers = await db.TokenTrades
                .Where(t => t.Mint == mint && t.TxType == "buy")
                .Select(t => t.TraderPublicKey)
                .Distinct()
                .ToListAsync(ct);
            var inCluster = buyers.Count(b => clusterMemberSet.Contains(b));
            clusterCountByMint[mint] = inCluster;

            // Phase C: součet wins history napříč buyery — replication signal.
            var pumpHistory = buyers.Sum(b => winHistoryByWallet.GetValueOrDefault(b, 0));
            clusterPumpHistoryByMint[mint] = pumpHistory;

            // Reputation counts — kolik Trusted (1) a Blacklisted (3) buyerů.
            var trustedCount = buyers.Count(b => reputationMap.TryGetValue(b, out var r) && r == 1);
            var blacklistedCount = buyers.Count(b => reputationMap.TryGetValue(b, out var r) && r == 3);
            trustedBuyersByMint[mint] = trustedCount;
            blacklistedBuyersByMint[mint] = blacklistedCount;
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
            clusterPumpHistoryByMint.TryGetValue(v1.Mint, out var clusterPumpHistory);
            trustedBuyersByMint.TryGetValue(v1.Mint, out var trustedBuyers);
            blacklistedBuyersByMint.TryGetValue(v1.Mint, out var blacklistedBuyers);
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
                ClusterPumpHistoryScore = clusterPumpHistory,
                TrustedBuyersCount = trustedBuyers,
                BlacklistedBuyersCount = blacklistedBuyers,
                SimilarTokensCount = similar.total,
                SimilarPumpedTokensCount = similar.pumpRelated
            };

            // V7 Narrative — klasifikuj a aplikuj multiplier (cached state).
            var (narrCategory, narrMultiplier) = await narrativeService.GetMultiplierAsync(pf.Name, pf.Symbol, ct);
            pf.NarrativeCategory = (int)narrCategory;
            pf.NarrativeMultiplier = narrMultiplier;

            (pf.Subtotal, pf.FinalScore, pf.Status, pf.Summary) = ComputeFinalScore(pf);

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

        // 11) Decision log — pro nové Signal/Buy/StrongBuy zapiš do decision_logs (idempotent per mint).
        var decisionRepo = scope.ServiceProvider.GetRequiredService<Application.Interfaces.IDecisionLogRepository>();
        var alertNotifier = scope.ServiceProvider.GetRequiredService<Application.Interfaces.IAlertNotifier>();
        var newDecisionEntities = BuildDecisions(profiles, now);
        var inserted = newDecisionEntities.Count > 0
            ? await decisionRepo.InsertNewAsync(newDecisionEntities, ct)
            : Array.Empty<DecisionLogEntity>();
        var insertedDecisions = inserted.Count;

        // 12) Phase 7 alerts — pošli Discord/Telegram pro nové decisions (idempotent díky InsertNew).
        if (alertNotifier.IsEnabled && inserted.Count > 0)
        {
            foreach (var d in inserted)
            {
                await alertNotifier.NotifyDecisionAsync(d, ct);
            }
        }

        sw.Stop();

        var statuses = profiles.GroupBy(p => p.Status).ToDictionary(g => g.Key, g => g.Count());
        var topProfile = profiles.OrderByDescending(p => p.FinalScore).FirstOrDefault();

        _logger.LogInformation(
            "TokenProfileAggregator done: {Total} profiles ({Skip} skip, {Watch} watch, {Signal} signal), {NewDecisions} new decisions, top={Mint} score={Score}, dur={Dur}ms",
            totalUpserted,
            statuses.GetValueOrDefault((int)TokenProfileStatus.Skip),
            statuses.GetValueOrDefault((int)TokenProfileStatus.Watch),
            statuses.GetValueOrDefault((int)TokenProfileStatus.Signal),
            insertedDecisions,
            ShortMint(topProfile?.Mint ?? ""), topProfile?.FinalScore ?? 0,
            sw.ElapsedMilliseconds);
    }

    /// <summary>
    /// Vyber profily co dosáhly Signal nebo Watch (FinalScore ≥ 60) a převést na DecisionLogEntity.
    /// Repository pak filter mintů které už v logu jsou (idempotent).
    /// </summary>
    private static List<DecisionLogEntity> BuildDecisions(List<TokenProfileEntity> profiles, DateTime now)
    {
        var result = new List<DecisionLogEntity>();
        foreach (var p in profiles)
        {
            // Loguj jen pozitivní decisions (Signal nebo Watch). Skip nemá smysl logovat (96% případů).
            if (p.Status < (int)TokenProfileStatus.Watch) continue;

            var action = p.Status == (int)TokenProfileStatus.Signal && p.FinalScore >= 100
                ? Domain.Enums.DecisionAction.StrongBuy
                : p.Status == (int)TokenProfileStatus.Signal
                    ? Domain.Enums.DecisionAction.Buy
                    : Domain.Enums.DecisionAction.Watch;

            result.Add(new DecisionLogEntity
            {
                Mint = p.Mint,
                Symbol = p.Symbol,
                Name = p.Name,
                DevWallet = p.DevWallet,
                DecidedAtUtc = now,
                DetectedAtUtc = p.FirstSeenAtUtc,
                Action = (int)action,
                V2Score = p.V2Score,
                V3Score = p.V3Score,
                V4Score = p.V4Score,
                V5Score = p.V5Score,
                V6Score = p.V6Score,
                Narrative = p.NarrativeCategory,
                NarrativeMultiplier = p.NarrativeMultiplier,
                Subtotal = p.Subtotal,
                FinalScore = p.FinalScore,
                MarketCapSolAtDecision = p.V4MarketCapSol,
                Rating = (int)Domain.Enums.DecisionRating.Pending
            });
        }
        return result;
    }

    /// <summary>
    /// Per docs/01-DETEKCE/99-scoring-algoritmus.md:
    /// subtotal = V2(0-25) + V3(0-25) + V4(0-20) + V5(0-20) + V6(0-10) = 0-100
    /// final    = subtotal × narrative_multiplier (0.7-1.5) → 0-150
    /// V1 PASS = gate (FAIL → 0 = Skip).
    /// Hard penalties (rug indicators) snižují subtotal před aplikací multiplieru.
    /// Network signals (cluster + similarity) přidávají bonus k subtotálu.
    /// Status thresholds: ≥100 Signal (Strong), 75-100 Signal, 60-75 Watch, <60 Skip.
    /// </summary>
    internal static (int subtotal, int finalScore, int status, string? summary) ComputeFinalScore(TokenProfileEntity p)
    {
        if (!p.PassedV1) return (0, 0, (int)TokenProfileStatus.Skip, "V1 fail (security)");

        // Per-layer points (each Score 0-10 mapped to doc weights).
        var v2Pts = (int)Math.Round(p.V2Score * 2.5m);   // 0-25
        var v3Pts = (int)Math.Round(p.V3Score * 2.5m);   // 0-25
        var v4Pts = p.V4Score * 2;                        // 0-20
        var v5Pts = p.V5Score * 2;                        // 0-20
        var v6Pts = p.V6Score;                            // 0-10
        var subtotal = v2Pts + v3Pts + v4Pts + v5Pts + v6Pts;

        // Network bonus 0-45 (přidaný nad rámec 100 — proven follow-the-money má váhu).
        int networkBonus = 0;
        if (p.ClusterMembersBought >= 3) networkBonus += 8;
        else if (p.ClusterMembersBought >= 1) networkBonus += 4;
        if (p.SimilarPumpedTokensCount >= 1) networkBonus += 7;
        // Phase C: cluster pump history — buyers v cluster s historickými winners.
        if (p.ClusterPumpHistoryScore >= 10) networkBonus += 15;       // strong replication signal
        else if (p.ClusterPumpHistoryScore >= 3) networkBonus += 8;    // moderate
        // Reputation: trusted/blacklisted buyers signal (auto-classified WalletReputationScorer).
        if (p.TrustedBuyersCount >= 3) networkBonus += 15;             // 3+ proven winners koupili
        else if (p.TrustedBuyersCount >= 1) networkBonus += 5;
        if (p.BlacklistedBuyersCount >= 3) networkBonus -= 20;         // rug ring members buying = avoid
        else if (p.BlacklistedBuyersCount >= 1) networkBonus -= 5;
        subtotal += networkBonus;

        // Hard penalties (rug indicators).
        if (p.V3DeveloperSubWallets > 0) subtotal -= 20;
        if (p.V4DeveloperBuyers > 0) subtotal -= 15;
        if (p.V4DumpOutcomes > 0 && p.V4PumpOutcomes == 0) subtotal -= 10;

        // Hard bonuses (proven pumping pattern).
        if (p.V4PumpOutcomes >= 2) subtotal += 10;

        subtotal = Math.Clamp(subtotal, 0, 145); // headroom: +30 cluster + +15 trusted (penalty -20 max)

        // V7 Narrative multiplier (0.7-1.5). 1.0 = neutral default.
        var multiplier = p.NarrativeMultiplier > 0m ? p.NarrativeMultiplier : 1.0m;
        var final = (int)Math.Round(subtotal * multiplier);
        final = Math.Clamp(final, 0, 150);

        var status = final >= 75 ? TokenProfileStatus.Signal
                   : final >= 60 ? TokenProfileStatus.Watch
                   : TokenProfileStatus.Skip;

        var summary = BuildSummary(p, final);
        return (subtotal, final, (int)status, summary);
    }

    private static string BuildSummary(TokenProfileEntity p, int final)
    {
        var parts = new List<string>();
        if (p.NarrativeMultiplier >= 1.3m) parts.Add($"hot {(Narrative)p.NarrativeCategory} ×{p.NarrativeMultiplier:0.0}");
        else if (p.NarrativeMultiplier <= 0.85m && p.NarrativeMultiplier > 0)
            parts.Add($"cold {(Narrative)p.NarrativeCategory} ×{p.NarrativeMultiplier:0.0}");
        if (p.V4PumpOutcomes >= 2) parts.Add($"pump x{p.V4PumpOutcomes}");
        if (p.V6Score >= 6) parts.Add($"social ({p.V6Score})");
        if (p.V5TotalSmartBuyers >= 3) parts.Add($"smart cluster ({p.V5TotalSmartBuyers})");
        if (p.V4SmartBuyers >= 2) parts.Add($"v4 smart ({p.V4SmartBuyers})");
        if (p.SimilarPumpedTokensCount > 0) parts.Add($"follows {p.SimilarPumpedTokensCount} pump");
        if (p.ClusterMembersBought >= 3) parts.Add($"cluster ({p.ClusterMembersBought})");
        if (p.ClusterPumpHistoryScore >= 3) parts.Add($"cluster wins ({p.ClusterPumpHistoryScore})");
        if (p.TrustedBuyersCount >= 1) parts.Add($"🟢 trusted ({p.TrustedBuyersCount})");
        if (p.BlacklistedBuyersCount >= 1) parts.Add($"🔴 blacklist ({p.BlacklistedBuyersCount})");
        if (p.V3DeveloperSubWallets > 0) parts.Add($"⚠ devSubWallet ({p.V3DeveloperSubWallets})");
        if (p.V4DeveloperBuyers > 0) parts.Add("⚠ dev buying");
        if (p.V4DumpOutcomes > 0) parts.Add($"dump x{p.V4DumpOutcomes}");
        return parts.Count > 0 ? string.Join(", ", parts) : null!;
    }

    private static string ShortMint(string m) => m.Length > 8 ? m[..4] + "…" + m[^4..] : m;
}
