using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// WalletPerformanceTracker — periodicky (30 min) recompute per-wallet metrics
/// z token_trades + v4_velocity_checks (Pump outcomes).
///
/// Aggregates:
///  - Trade counts (buy/sell/distinct tokens)
///  - SOL volume + estimated realized PnL
///  - Win/loss/neutral count na základě V4 outcomes
///  - Avg hold duration (buy → sell time per token)
///  - BC phase preference (fresh BC > 70% vs mature < 50%)
///  - Time-of-day patterns (median UTC hour, spread)
///  - Burst windows (5+ tokens kupil v 1h = bot pattern)
///  - Composite performance score 0-100
///
/// Slouží jako richer foundation pro SmartMoney klasifikaci.
/// </summary>
public sealed class WalletPerformanceTracker : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(30);
    private const int MinBuysToTrack = 2;  // skip wallets s < 2 buys (noise)

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WalletPerformanceTracker> _logger;

    public WalletPerformanceTracker(IServiceScopeFactory scopeFactory, ILogger<WalletPerformanceTracker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("WalletPerformanceTracker starting, tick={Min}min", TickInterval.TotalMinutes);

        // Initial settle 2 min — necháme worker startups dokončit.
        try { await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await ComputeAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "WalletPerformanceTracker tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task ComputeAsync(CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var repo = scope.ServiceProvider.GetRequiredService<Application.Interfaces.IWalletPerformanceRepository>();

        // 1) Get V4 winners (Pump outcomes) + losers (Dump) + neutrals — pro per-buy classification.
        var v4Outcomes = await db.V4VelocityChecks
            .Where(c => c.OutcomeStatus1h > 0)  // klasifikováno (Pump=1, Neutral=2, Dump=3)
            .GroupBy(c => c.Mint)
            .Select(g => new { Mint = g.Key, Outcome = g.Min(c => c.OutcomeStatus1h) })  // first outcome
            .ToListAsync(ct);

        var pumpMints = v4Outcomes.Where(o => o.Outcome == 1).Select(o => o.Mint).ToHashSet();
        var dumpMints = v4Outcomes.Where(o => o.Outcome == 3).Select(o => o.Mint).ToHashSet();
        var neutralMints = v4Outcomes.Where(o => o.Outcome == 2).Select(o => o.Mint).ToHashSet();

        // 2) Get all distinct buyers s ≥ MinBuysToTrack buys.
        var buyerStats = await db.TokenTrades
            .Where(t => t.TxType == "buy")
            .GroupBy(t => t.TraderPublicKey)
            .Select(g => new
            {
                Address = g.Key,
                BuyCount = g.Count(),
                DistinctTokens = g.Select(t => t.Mint).Distinct().Count(),
                TotalSol = g.Sum(t => t.SolAmount)
            })
            .Where(x => x.BuyCount >= MinBuysToTrack)
            .ToListAsync(ct);

        if (buyerStats.Count == 0) return;

        // 3) Sell aggregates per wallet.
        var sellStats = await db.TokenTrades
            .Where(t => t.TxType == "sell")
            .GroupBy(t => t.TraderPublicKey)
            .Select(g => new
            {
                Address = g.Key,
                SellCount = g.Count(),
                TotalSol = g.Sum(t => t.SolAmount)
            })
            .ToDictionaryAsync(x => x.Address, x => new { x.SellCount, x.TotalSol }, ct);

        // 4) Per-wallet enriched data — full trades pro hold duration + BC % + UTC hour.
        var addresses = buyerStats.Select(b => b.Address).ToList();
        var allTradesForBuyers = await db.TokenTrades
            .Where(t => addresses.Contains(t.TraderPublicKey))
            .Select(t => new TradeRow(
                t.TraderPublicKey, t.Mint, t.TxType, t.SolAmount,
                t.ReceivedAtUtc, t.VSolInBondingCurve, t.MarketCapSol))
            .ToListAsync(ct);

        var tradesByWallet = allTradesForBuyers
            .GroupBy(t => t.TraderPublicKey)
            .ToDictionary(g => g.Key, g => g.OrderBy(t => t.ReceivedAtUtc).ToList());

        // 5) Build performance entities.
        var now = DateTime.UtcNow;
        var entities = new List<WalletPerformanceEntity>(buyerStats.Count);

        foreach (var stat in buyerStats)
        {
            var addr = stat.Address;
            sellStats.TryGetValue(addr, out var sells);
            tradesByWallet.TryGetValue(addr, out var trades);
            trades ??= new();

            var winningBuys = trades.Count(t => t.TxType == "buy" && pumpMints.Contains(t.Mint));
            var losingBuys = trades.Count(t => t.TxType == "buy" && dumpMints.Contains(t.Mint));
            var neutralBuys = trades.Count(t => t.TxType == "buy" && neutralMints.Contains(t.Mint));
            var classifiedBuys = winningBuys + losingBuys + neutralBuys;
            var winRate = classifiedBuys > 0 ? Math.Round((decimal)winningBuys / classifiedBuys, 4) : 0m;

            // Hold duration — pro každý token s buy+sell, compute time delta.
            var holdMinutes = ComputeAvgHoldMinutes(trades);

            // BC phase preference.
            var (freshPct, maturePct) = ComputeBcPhasePreference(trades);

            // Time pattern — median UTC hour, spread.
            var (medianHour, hourSpread) = ComputeTimePattern(trades);

            // Burst windows — kolikrát kupil 5+ tokenů v 1h.
            var burstCount = ComputeBurstWindows(trades);

            // Composite score 0-100.
            var perfScore = ComputeCompositeScore(winRate, classifiedBuys, holdMinutes, hourSpread, burstCount);

            entities.Add(new WalletPerformanceEntity
            {
                Address = addr,
                LastComputedAtUtc = now,
                BuyTxCount = stat.BuyCount,
                SellTxCount = sells?.SellCount ?? 0,
                DistinctTokensBought = stat.DistinctTokens,
                TotalBuySolVolume = stat.TotalSol,
                TotalSellSolVolume = sells?.TotalSol ?? 0m,
                EstimatedRealizedPnLSol = (sells?.TotalSol ?? 0m) - stat.TotalSol,
                WinningBuysCount = winningBuys,
                LosingBuysCount = losingBuys,
                NeutralBuysCount = neutralBuys,
                WinRate = winRate,
                AvgHoldMinutes = holdMinutes,
                FreshBcBuyPct = freshPct,
                MatureBuyPct = maturePct,
                MedianUtcHour = medianHour,
                HourSpread = hourSpread,
                BurstWindowsCount = burstCount,
                PerformanceScore = perfScore
            });
        }

        await repo.UpsertBatchAsync(entities, ct);
        sw.Stop();

        var topPerformers = entities.OrderByDescending(e => e.PerformanceScore).Take(5).ToList();
        _logger.LogInformation(
            "WalletPerformanceTracker done: {Count} wallets profiled (top score={Top}, max winrate={MaxWR:0.0%}), dur={Dur}ms",
            entities.Count, topPerformers.FirstOrDefault()?.PerformanceScore ?? 0,
            entities.Max(e => e.WinRate), sw.ElapsedMilliseconds);
    }

    private static decimal ComputeAvgHoldMinutes(List<TradeRow> trades)
    {
        var byMint = trades.GroupBy(t => t.Mint);
        var holdTimes = new List<double>();
        foreach (var grp in byMint)
        {
            var firstBuy = grp.FirstOrDefault(t => t.TxType == "buy");
            var firstSell = grp.FirstOrDefault(t => t.TxType == "sell" && firstBuy != null && t.ReceivedAtUtc > firstBuy.ReceivedAtUtc);
            if (firstBuy != null && firstSell != null)
            {
                var delta = (firstSell.ReceivedAtUtc - firstBuy.ReceivedAtUtc).TotalMinutes;
                if (delta > 0 && delta < 7 * 24 * 60) holdTimes.Add(delta);
            }
        }
        if (holdTimes.Count == 0) return 0m;
        return Math.Round((decimal)holdTimes.Average(), 2);
    }

    private static (decimal freshPct, decimal maturePct) ComputeBcPhasePreference(List<TradeRow> trades)
    {
        var buys = trades.Where(t => t.TxType == "buy").ToList();
        if (buys.Count == 0) return (0m, 0m);

        // Pump.fun bonding curve cap ~85 SOL pre-migration. PumpPortal posílá raw lamports.
        var freshCount = buys.Count(t => t.VSolInBondingCurve < 25_000_000_000m);
        var matureCount = buys.Count(t => t.VSolInBondingCurve > 50_000_000_000m);
        return (
            Math.Round(100m * freshCount / buys.Count, 2),
            Math.Round(100m * matureCount / buys.Count, 2));
    }

    private static (int median, decimal spread) ComputeTimePattern(List<TradeRow> trades)
    {
        var hours = trades.Select(t => t.ReceivedAtUtc.Hour).ToList();
        if (hours.Count == 0) return (0, 0m);
        var sorted = hours.OrderBy(h => h).ToList();
        var median = sorted[sorted.Count / 2];
        var avg = hours.Average();
        var variance = hours.Sum(h => (h - avg) * (h - avg)) / hours.Count;
        var stdev = Math.Sqrt(variance);
        return (median, Math.Round((decimal)stdev, 2));
    }

    private static int ComputeBurstWindows(List<TradeRow> trades)
    {
        var buys = trades.Where(t => t.TxType == "buy").OrderBy(t => t.ReceivedAtUtc).ToList();
        if (buys.Count < 5) return 0;

        int bursts = 0;
        for (int i = 0; i + 4 < buys.Count; i++)
        {
            var window = (buys[i + 4].ReceivedAtUtc - buys[i].ReceivedAtUtc).TotalMinutes;
            if (window <= 60) bursts++;
        }
        return bursts;
    }

    private static int ComputeCompositeScore(decimal winRate, int classifiedBuys, decimal holdMinutes, decimal hourSpread, int burstCount)
    {
        // Composite scoring 0-100:
        //  - WinRate (0-50 points): higher = better trader
        //  - Sample size (0-15): more classified buys = more reliable
        //  - Hold pattern (0-15): 5-60 min hold = sweet spot (not paper hands, not bag holder)
        //  - Time spread (0-10): high spread = human (low = bot)
        //  - Burst penalty (0 to -20): 10+ bursts = obvious bot
        var winScore = (int)Math.Min(50m, winRate * 100m);  // 100% winrate = 50 pts
        var sampleScore = Math.Min(15, classifiedBuys);  // 15 buys = max
        var holdScore = holdMinutes >= 5 && holdMinutes <= 60 ? 15 : (holdMinutes > 60 ? 10 : 5);
        var spreadScore = hourSpread >= 4 ? 10 : (int)(hourSpread * 2);  // spread 4+ = max
        var burstPenalty = Math.Min(20, burstCount * 2);  // 10 bursts = -20

        var total = winScore + sampleScore + holdScore + spreadScore - burstPenalty;
        return Math.Max(0, Math.Min(100, total));
    }

    private sealed record TradeRow(
        string TraderPublicKey,
        string Mint,
        string TxType,
        decimal SolAmount,
        DateTime ReceivedAtUtc,
        decimal VSolInBondingCurve,
        decimal MarketCapSol);
}
