using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// MarketRegimeAggregator — periodicky (15 min) snapshotuje "stav trhu" pro rolling okna 1h/6h/24h/7d.
///
/// Slouží jako:
///  - vstup pro AdaptiveCalibrator (Phase 3) — z P50/P75/P90 peaks vypočítává nové prahy
///  - data source pro Market Regime UI (Phase 1.3) — uživatel vidí jak se trh chová
///
/// Snapshots jsou append-only (lehké inserty 4 řádků/15min × 96 ticks/den = ~400 řádků/den).
/// </summary>
public sealed class MarketRegimeAggregator : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(2);
    private static readonly int[] WindowHoursList = new[] { 1, 6, 24, 168 };

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MarketRegimeAggregator> _logger;

    public MarketRegimeAggregator(IServiceScopeFactory scopeFactory, ILogger<MarketRegimeAggregator> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MarketRegimeAggregator starting, tick={Min}min, windows={Windows}",
            TickInterval.TotalMinutes, string.Join(",", WindowHoursList));

        try { await Task.Delay(InitialDelay, stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await TickAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "MarketRegimeAggregator tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var now = DateTime.UtcNow;

        // Paralelizace přes okna — každé používá vlastní scope/DbContext (EF Core není thread-safe per-context).
        var tasks = WindowHoursList.Select(async windowHours =>
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
            var repo = scope.ServiceProvider.GetRequiredService<IMarketRegimeRepository>();
            var snap = await ComputeSnapshotAsync(db, now, windowHours, ct);
            await repo.AddAsync(snap, ct);
            return windowHours;
        });
        var done = await Task.WhenAll(tasks);

        sw.Stop();
        _logger.LogInformation("MarketRegimeAggregator: snapshots persisted for windows {Windows}, dur={Dur}ms",
            string.Join(",", done), sw.ElapsedMilliseconds);
    }

    private static async Task<MarketRegimeSnapshotEntity> ComputeSnapshotAsync(
        TradingDbContext db, DateTime now, int windowHours, CancellationToken ct)
    {
        var since = now.AddHours(-windowHours);

        // Detection funnel — pump_portal_create_events + V1-V6 checks v okně.
        var tokensDetected = await db.PumpPortalCreateEvents
            .CountAsync(e => e.ReceivedAtUtc >= since, ct);

        var v1Total = await db.V1SecurityChecks.CountAsync(c => c.CheckedAtUtc >= since, ct);
        var v1Passed = await db.V1SecurityChecks.CountAsync(c => c.CheckedAtUtc >= since && c.PassedV1, ct);
        var v2Total = await db.V2DevWalletChecks.CountAsync(c => c.CheckedAtUtc >= since, ct);
        var v3Total = await db.V3HoldersChecks.CountAsync(c => c.CheckedAtUtc >= since, ct);
        var v4Total = await db.V4VelocityChecks.CountAsync(c => c.CheckedAtUtc >= since, ct);
        var v4Validated = await db.V4VelocityChecks.CountAsync(c => c.CheckedAtUtc >= since && c.OutcomeStatus1h > 0, ct);
        var v4Pump = await db.V4VelocityChecks.CountAsync(c => c.CheckedAtUtc >= since && c.OutcomeStatus1h == 1, ct);
        var v4Neutral = await db.V4VelocityChecks.CountAsync(c => c.CheckedAtUtc >= since && c.OutcomeStatus1h == 2, ct);
        var v4Dump = await db.V4VelocityChecks.CountAsync(c => c.CheckedAtUtc >= since && c.OutcomeStatus1h == 3, ct);
        var v5Total = await db.V5SmartMoneyChecks.CountAsync(c => c.CheckedAtUtc >= since, ct);
        var v6Total = await db.V6SocialChecks.CountAsync(c => c.CheckedAtUtc >= since, ct);

        // Decision funnel.
        var decisionsLogged = await db.DecisionLogs.CountAsync(d => d.DecidedAtUtc >= since, ct);
        var decisionsWatch = await db.DecisionLogs.CountAsync(d => d.DecidedAtUtc >= since && d.FinalScore >= 60, ct);
        var decisionsBuy = await db.DecisionLogs.CountAsync(d => d.DecidedAtUtc >= since && d.FinalScore >= 75, ct);
        var decisionsStrongBuy = await db.DecisionLogs.CountAsync(d => d.DecidedAtUtc >= since && d.FinalScore >= 100, ct);

        // Peak multi distribution — ze success outcomes (Pump+Neutral, kde delta != -100).
        // Delta v % je relativní change od MarketCapSolAtCheck po 1h.
        // Multi = 1 + delta/100. Computováno na pump_neutral subset.
        var peakDeltas = await db.V4VelocityChecks
            .Where(c => c.CheckedAtUtc >= since
                     && c.OutcomeStatus1h > 0
                     && c.OutcomeStatus1h <= 3
                     && c.OutcomeMcDeltaPct1h.HasValue
                     && c.OutcomeMcDeltaPct1h.Value > -100m)
            .Select(c => c.OutcomeMcDeltaPct1h!.Value)
            .ToListAsync(ct);

        var multis = peakDeltas.Select(d => 1m + d / 100m).OrderBy(m => m).ToList();
        decimal p50 = 0m, p75 = 0m, p90 = 0m, max = 0m;
        if (multis.Count > 0)
        {
            p50 = Percentile(multis, 0.50);
            p75 = Percentile(multis, 0.75);
            p90 = Percentile(multis, 0.90);
            max = multis[^1];
        }

        var pumpRatePct = v4Validated > 0 ? Math.Round(100m * v4Pump / v4Validated, 2) : 0m;
        var deadDumpRatePct = v4Validated > 0
            ? Math.Round(100m * (v4Dump - peakDeltas.Count(d => d > -100m && d <= -30m)) / v4Validated, 2)
            : 0m;

        // Position outcomes.
        var positionsClosed = await db.Positions.CountAsync(p => p.ClosedAtUtc != null && p.ClosedAtUtc >= since, ct);
        var positionsWinners = await db.Positions
            .CountAsync(p => p.ClosedAtUtc != null && p.ClosedAtUtc >= since && p.RealizedPnLUsd > 0, ct);
        var winRatePct = positionsClosed > 0 ? Math.Round(100m * positionsWinners / positionsClosed, 2) : 0m;
        var realizedPnL = await db.Positions
            .Where(p => p.ClosedAtUtc != null && p.ClosedAtUtc >= since)
            .SumAsync(p => p.RealizedPnLUsd, ct);

        return new MarketRegimeSnapshotEntity
        {
            SnapshotAtUtc = now,
            WindowHours = windowHours,
            TokensDetected = tokensDetected,
            V1Checked = v1Total,
            V1Passed = v1Passed,
            V2Checked = v2Total,
            V3Checked = v3Total,
            V4Checked = v4Total,
            V4Validated = v4Validated,
            V4PumpCount = v4Pump,
            V4DumpCount = v4Dump,
            V4NeutralCount = v4Neutral,
            V5Checked = v5Total,
            V6Checked = v6Total,
            DecisionsLogged = decisionsLogged,
            DecisionsWatch = decisionsWatch,
            DecisionsBuy = decisionsBuy,
            DecisionsStrongBuy = decisionsStrongBuy,
            PeakMultiP50 = p50,
            PeakMultiP75 = p75,
            PeakMultiP90 = p90,
            PeakMultiMax = max,
            PumpRatePct = pumpRatePct,
            DeadDumpRatePct = deadDumpRatePct,
            PositionsClosed = positionsClosed,
            PositionsWinners = positionsWinners,
            PositionWinRatePct = winRatePct,
            RealizedPnLUsd = realizedPnL,
            SampleSize = v4Validated,
            RawJson = "{}"
        };
    }

    /// <summary>Linear interpolation percentile na seřazené listu.</summary>
    private static decimal Percentile(List<decimal> sortedValues, double percentile)
    {
        if (sortedValues.Count == 0) return 0m;
        if (sortedValues.Count == 1) return sortedValues[0];
        var rank = percentile * (sortedValues.Count - 1);
        var lo = (int)Math.Floor(rank);
        var hi = (int)Math.Ceiling(rank);
        if (lo == hi) return sortedValues[lo];
        var weight = (decimal)(rank - lo);
        return sortedValues[lo] + (sortedValues[hi] - sortedValues[lo]) * weight;
    }
}
