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
    // Defaults — fallback hodnoty když AdaptiveSettings nemá override.
    private const decimal ValidationDelayMinDefault = 90m;
    private const decimal WindowStartOffsetMinDefault = 30m;
    private const decimal WindowEndOffsetMinDefault = 90m;
    private const decimal PumpThresholdPctDefault = 30m;
    private const decimal DumpThresholdPctDefault = -30m;

    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(5);
    private const int BatchSize = 100;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IAdaptiveSettingsService _settings;
    private readonly ILogger<V4BacktestWorker> _logger;

    public V4BacktestWorker(IServiceScopeFactory scopeFactory, IAdaptiveSettingsService settings, ILogger<V4BacktestWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = settings;
        _logger = logger;
    }

    private TimeSpan ValidationDelay => TimeSpan.FromMinutes((double)_settings.GetCached(AdaptiveSettingKeys.ValidationDelayMin, ValidationDelayMinDefault));
    private TimeSpan WindowStartOffset => TimeSpan.FromMinutes((double)_settings.GetCached(AdaptiveSettingKeys.WindowStartOffsetMin, WindowStartOffsetMinDefault));
    private TimeSpan WindowEndOffset => TimeSpan.FromMinutes((double)_settings.GetCached(AdaptiveSettingKeys.WindowEndOffsetMin, WindowEndOffsetMinDefault));
    private decimal PumpThresholdPct => _settings.GetCached(AdaptiveSettingKeys.PumpThresholdPct, PumpThresholdPctDefault);
    private decimal DumpThresholdPct => _settings.GetCached(AdaptiveSettingKeys.DumpThresholdPct, DumpThresholdPctDefault);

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

        int pumpCount = 0, dumpCount = 0, neutralCount = 0, deadDumpCount = 0;

        foreach (var check in pending)
        {
            if (ct.IsCancellationRequested) break;

            // Validation window: 30-90 min od checkpointu (1h target ± 30 min tolerance).
            // Široké okno řeší fakt že memecoiny obchodují sporadicky — 5m exact window selhával 100%.
            var windowStart = check.CheckedAtUtc + WindowStartOffset;
            var windowEnd = check.CheckedAtUtc + WindowEndOffset;
            var validatedMc = await tradeRepo.GetLatestMcInRangeAsync(check.Mint, windowStart, windowEnd, ct);

            if (validatedMc == 0m)
            {
                // Žádný trade v 30-90 min okně = token de-facto mrtvý (rug, dead, no liquidity).
                // Klasifikujeme jako Dump s -100% delta (effective total loss).
                check.OutcomeStatus1h = (int)V4OutcomeStatus.Dump;
                check.OutcomeMcDeltaPct1h = -100m;
                deadDumpCount++;
                continue;
            }

            var deltaPct = (validatedMc / check.MarketCapSolAtCheck - 1m) * 100m;
            check.OutcomeMcDeltaPct1h = deltaPct;

            if (deltaPct >= PumpThresholdPct) { check.OutcomeStatus1h = (int)V4OutcomeStatus.Pump; pumpCount++; }
            else if (deltaPct <= DumpThresholdPct) { check.OutcomeStatus1h = (int)V4OutcomeStatus.Dump; dumpCount++; }
            else { check.OutcomeStatus1h = (int)V4OutcomeStatus.Neutral; neutralCount++; }
        }

        await db.SaveChangesAsync(ct);

        _logger.LogInformation("V4 backtest: validated {Total} checks (pump={Pump} neutral={Neutral} dump={Dump} deadDump={DeadDump})",
            pending.Count, pumpCount, neutralCount, dumpCount, deadDumpCount);
    }
}
