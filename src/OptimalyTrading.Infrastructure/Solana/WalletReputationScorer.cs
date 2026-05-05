using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Worker — každých 15 min přepočítá WalletReputation pro všechny smart_wallets.
///
/// Logika (composite signals):
///  TRUSTED  ← perf score ≥ 50 NEBO 3+ winning shared tokens v co-buyer cluster NEBO successful dev
///  BLACKLISTED ← serial rugger (5+ tokens avg peak < 1.5×) NEBO known dev sub-wallet NEBO rug ring member
///  RISKY ← sniper bot pattern (≥5 burst windows) NEBO low perf v low-quality clusteru
///  UNKNOWN ← default
///
/// Trusted/Blacklisted lasts → TokenProfileAggregator počítá count Trusted/Blacklisted buyers per token,
/// aplikuje score boost (+15) / penalty (-20).
/// </summary>
public sealed class WalletReputationScorer : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(2);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WalletReputationScorer> _logger;

    public WalletReputationScorer(IServiceScopeFactory scopeFactory, ILogger<WalletReputationScorer> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("WalletReputationScorer starting, tick={Min}min", TickInterval.TotalMinutes);
        try { await Task.Delay(InitialDelay, stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await TickAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "WalletReputationScorer tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();

        // 1) Načti všechny smart wallets (~1666).
        var wallets = await db.SmartWallets
            .Where(s => s.IsActive)
            .ToListAsync(ct);
        if (wallets.Count == 0) return;

        var addresses = wallets.Select(w => w.Address).ToList();

        // 2) Performance map.
        var perfMap = await db.WalletPerformances
            .Where(p => addresses.Contains(p.Address))
            .ToDictionaryAsync(p => p.Address, p => p, ct);

        // 3) Co-buyer winning history per address.
        var winningEdges = await db.WalletCoBuyerEdges
            .Where(e => e.SharedWinningTokensCount > 0
                     && (addresses.Contains(e.WalletA) || addresses.Contains(e.WalletB)))
            .Select(e => new { e.WalletA, e.WalletB, e.SharedWinningTokensCount })
            .ToListAsync(ct);
        var winningPerWallet = winningEdges
            .SelectMany(e => new[]
            {
                new { Wallet = e.WalletA, W = e.SharedWinningTokensCount },
                new { Wallet = e.WalletB, W = e.SharedWinningTokensCount }
            })
            .Where(x => addresses.Contains(x.Wallet))
            .GroupBy(x => x.Wallet)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.W));

        // 4) Funder info — kteří jsou v rug rings (3+ funded by same).
        var rugRingFunders = await db.WalletFunderEdges
            .Where(e => e.Error == null)
            .GroupBy(e => e.FunderWallet)
            .Where(g => g.Count() >= 3)
            .Select(g => g.Key)
            .ToListAsync(ct);
        var rugRingFundersSet = rugRingFunders.ToHashSet();

        // Wallets co byly funded by rug ring funder.
        var rugRingMembers = await db.WalletFunderEdges
            .Where(e => e.Error == null && rugRingFunders.Contains(e.FunderWallet))
            .Select(e => e.FundedWallet)
            .ToListAsync(ct);
        var rugRingMembersSet = rugRingMembers.ToHashSet();

        // 5) Dev history — past tokens a avg peak (jen pro Developer category).
        var devAddresses = wallets.Where(w => w.Category == (int)SmartWalletCategory.Developer)
            .Select(w => w.Address).ToList();
        var devPastStats = new Dictionary<string, (int PastCount, decimal AvgPeak)>();
        if (devAddresses.Count > 0)
        {
            var devPastTokens = await db.PumpPortalCreateEvents
                .Where(e => devAddresses.Contains(e.TraderPublicKey))
                .GroupBy(e => e.TraderPublicKey)
                .Select(g => new { Dev = g.Key, Mints = g.Select(e => e.Mint).Distinct().ToList() })
                .ToListAsync(ct);

            foreach (var d in devPastTokens)
            {
                var outcomes = await db.V4VelocityChecks
                    .Where(c => d.Mints.Contains(c.Mint) && c.OutcomeMcDeltaPct1h.HasValue)
                    .GroupBy(c => c.Mint)
                    .Select(g => g.Max(c => c.OutcomeMcDeltaPct1h!.Value))
                    .ToListAsync(ct);

                var avgPeak = outcomes.Count > 0
                    ? 1m + outcomes.Average() / 100m
                    : 0m;
                devPastStats[d.Dev] = (d.Mints.Count, avgPeak);
            }
        }

        // 6) Klasifikace per wallet.
        int updates = 0, trusted = 0, risky = 0, blacklisted = 0;
        var now = DateTime.UtcNow;

        foreach (var w in wallets)
        {
            var (rep, reason) = Classify(w, perfMap, winningPerWallet, rugRingMembersSet, devPastStats);
            if (w.Reputation != (int)rep || w.ReputationReason != reason)
            {
                w.Reputation = (int)rep;
                w.ReputationReason = reason;
                w.ReputationUpdatedAtUtc = now;
                updates++;
            }
            if (rep == WalletReputation.Trusted) trusted++;
            else if (rep == WalletReputation.Risky) risky++;
            else if (rep == WalletReputation.Blacklisted) blacklisted++;
        }

        if (updates > 0) await db.SaveChangesAsync(ct);

        sw.Stop();
        _logger.LogInformation("WalletReputationScorer done: {Total} wallets, trusted={T} risky={R} blacklisted={B}, {U} updates, dur={Dur}ms",
            wallets.Count, trusted, risky, blacklisted, updates, sw.ElapsedMilliseconds);
    }

    private static (WalletReputation Reputation, string Reason) Classify(
        Domain.Entities.SmartWalletEntity w,
        IReadOnlyDictionary<string, Domain.Entities.WalletPerformanceEntity> perfMap,
        IReadOnlyDictionary<string, int> winningPerWallet,
        HashSet<string> rugRingMembers,
        IReadOnlyDictionary<string, (int Past, decimal AvgPeak)> devPastStats)
    {
        // === BLACKLISTED checks (priority — strong negative signals) ===

        // Rug ring member — financován známým rug ring funderem.
        if (rugRingMembers.Contains(w.Address))
            return (WalletReputation.Blacklisted, "rug ring member (funded by known ring leader)");

        // Developer with poor history (5+ tokens, avg peak < 1.5×).
        if (w.Category == (int)SmartWalletCategory.Developer
            && devPastStats.TryGetValue(w.Address, out var devStats)
            && devStats.Past >= 5 && devStats.AvgPeak > 0 && devStats.AvgPeak < 1.5m)
        {
            return (WalletReputation.Blacklisted,
                $"serial rugger ({devStats.Past} tokens, avg peak {devStats.AvgPeak:0.0}×)");
        }

        // === TRUSTED checks ===

        // Successful dev — 3+ tokens avg peak ≥ 5×.
        if (w.Category == (int)SmartWalletCategory.Developer
            && devPastStats.TryGetValue(w.Address, out var sdev)
            && sdev.Past >= 3 && sdev.AvgPeak >= 5m)
        {
            return (WalletReputation.Trusted,
                $"successful dev ({sdev.Past} tokens, avg peak {sdev.AvgPeak:0.0}×)");
        }

        // High performance score.
        if (perfMap.TryGetValue(w.Address, out var perf))
        {
            if (perf.PerformanceScore >= 50)
                return (WalletReputation.Trusted, $"high performer (score {perf.PerformanceScore}/100, win rate {perf.WinRate:0%})");
        }

        // Cluster winning history — 3+ winning shared tokens.
        if (winningPerWallet.TryGetValue(w.Address, out var wins) && wins >= 3)
            return (WalletReputation.Trusted, $"cluster winner ({wins} winning shared tokens)");

        // === RISKY checks ===

        // Sniper bot pattern — 5+ burst windows.
        if (perfMap.TryGetValue(w.Address, out var perfR) && perfR.BurstWindowsCount >= 5)
            return (WalletReputation.Risky, $"sniper bot pattern ({perfR.BurstWindowsCount} burst windows)");

        // Sniper category s nízkým perf score.
        if (w.Category == (int)SmartWalletCategory.Sniper
            && perfMap.TryGetValue(w.Address, out var perfS)
            && perfS.PerformanceScore < 10)
        {
            return (WalletReputation.Risky, "low-quality sniper");
        }

        return (WalletReputation.Unknown, "");
    }
}
