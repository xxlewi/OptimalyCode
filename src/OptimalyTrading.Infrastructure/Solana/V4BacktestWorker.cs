using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// V4 self-backtest worker — periodicky validuje V4 checky 60+ min staré.
/// Pro každý check zjistí aktuální MC z token_trades a spočítá MC delta %.
/// Klasifikuje outcome (Pump/Neutral/Dump/Unknown) → naplní OutcomeStatus1h.
///
/// Účel: po měsíci běhu uvidíme accuracy V4 score per threshold:
/// "% V4 score≥7 checků skončilo Pump" = recall vysokého score.
/// </summary>
public sealed class V4BacktestWorker : BackgroundService
{
    private static readonly TimeSpan ValidationDelay = TimeSpan.FromMinutes(60);
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(5);
    private const decimal PumpThresholdPct = 30m;
    private const decimal DumpThresholdPct = -30m;
    private const int BatchSize = 100;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<V4BacktestWorker> _logger;

    public V4BacktestWorker(IServiceScopeFactory scopeFactory, ILogger<V4BacktestWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("V4BacktestWorker starting, interval={Min}min, validation delay={Delay}min",
            TickInterval.TotalMinutes, ValidationDelay.TotalMinutes);

        // Initial settle delay — necháme app stabilizovat než začneme validation.
        try { await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex)
            {
                _logger.LogError(ex, "V4BacktestWorker tick failed");
            }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }

        _logger.LogInformation("V4BacktestWorker stopping");
    }

    private async Task TickAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var tradeRepo = scope.ServiceProvider.GetRequiredService<ITokenTradeRepository>();

        var cutoff = DateTime.UtcNow - ValidationDelay;
        // Najdi V4 checks 60+ min staré, kde Outcome ještě nebylo spočítáno (Status=0)
        // a měli MC v době checku (jinak nelze počítat delta).
        var pending = await db.V4VelocityChecks
            .Where(c => c.CheckedAtUtc <= cutoff
                     && c.OutcomeStatus1h == 0
                     && c.MarketCapSolAtCheck > 0)
            .OrderBy(c => c.CheckedAtUtc)
            .Take(BatchSize)
            .ToListAsync(ct);

        if (pending.Count == 0) return;

        int pumpCount = 0, dumpCount = 0, neutralCount = 0, unknownCount = 0;

        foreach (var check in pending)
        {
            if (ct.IsCancellationRequested) break;

            // Aktuální MC = nejnovější trade pro mint v 5m okně kolem CheckedAtUtc + 1h.
            var validateAt = check.CheckedAtUtc + ValidationDelay;
            var window = validateAt.AddMinutes(-5);
            var metrics = await tradeRepo.GetWindowMetricsAsync(check.Mint, window, ct);

            if (metrics.LatestMarketCapSol == 0m)
            {
                check.OutcomeStatus1h = (int)V4OutcomeStatus.Unknown;
                unknownCount++;
                continue;
            }

            var deltaPct = (metrics.LatestMarketCapSol / check.MarketCapSolAtCheck - 1m) * 100m;
            check.OutcomeMcDeltaPct1h = deltaPct;

            if (deltaPct >= PumpThresholdPct) { check.OutcomeStatus1h = (int)V4OutcomeStatus.Pump; pumpCount++; }
            else if (deltaPct <= DumpThresholdPct) { check.OutcomeStatus1h = (int)V4OutcomeStatus.Dump; dumpCount++; }
            else { check.OutcomeStatus1h = (int)V4OutcomeStatus.Neutral; neutralCount++; }
        }

        await db.SaveChangesAsync(ct);

        _logger.LogInformation("V4 backtest: validated {Total} checks (pump={Pump} neutral={Neutral} dump={Dump} unknown={Unknown})",
            pending.Count, pumpCount, neutralCount, dumpCount, unknownCount);
    }
}
