using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// AdaptiveCalibrator — periodicky (1h tick) přepočítá doporučené hodnoty thresholds
/// z Market Regime snapshotu + Performance dat a zapíše je do AdaptiveSettings.
///
/// Konfigurovatelné chování:
///  - <see cref="SuggestOnly"/> = true (default) → loguje doporučení do
///    AdaptiveSettingHistory s source="suggested" ale NEPŘEPISUJE current setting.
///    Manual review → user pak může schválit přes UI.
///  - <see cref="SuggestOnly"/> = false → auto-apply změny. Phase 4 přidá safeguards.
///
/// 14 kalibrovaných parametrů viz tabulka v plánu.
/// </summary>
public sealed class AdaptiveCalibrator : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromHours(1);
    private static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(5);

    /// <summary>Min sample size aby kalibrace byla relevantní (zabránění overreact na malý vzorek).</summary>
    private const int MinSampleSize = 50;

    /// <summary>Window pro kalibraci — 24h dává rozumný balance: aktuální data, statisticky validní.</summary>
    private const int CalibrationWindowHours = 24;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IAdaptiveSettingsService _settings;
    private readonly ILogger<AdaptiveCalibrator> _logger;
    private readonly bool _autoApplyEnabled;

    public AdaptiveCalibrator(
        IServiceScopeFactory scopeFactory,
        IAdaptiveSettingsService settings,
        IOptions<SolanaOptions> options,
        ILogger<AdaptiveCalibrator> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = settings;
        _logger = logger;
        _autoApplyEnabled = options.Value.AdaptiveAutoApplyEnabled;
    }

    /// <summary>Suggest-only = true → jen log do history, false → auto-apply (s safeguards bounds).</summary>
    private bool SuggestOnly => !_autoApplyEnabled;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AdaptiveCalibrator starting, tick={Min}min, window={H}h, autoApply={Mode}",
            TickInterval.TotalMinutes, CalibrationWindowHours, _autoApplyEnabled);

        try { await Task.Delay(InitialDelay, stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await TickAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "AdaptiveCalibrator tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var regimeRepo = scope.ServiceProvider.GetRequiredService<IMarketRegimeRepository>();

        var regime = await regimeRepo.GetLatestAsync(CalibrationWindowHours, ct);
        if (regime == null)
        {
            _logger.LogInformation("AdaptiveCalibrator: no regime snapshot for {H}h window, skipping", CalibrationWindowHours);
            return;
        }

        if (regime.SampleSize < MinSampleSize)
        {
            _logger.LogInformation("AdaptiveCalibrator: sample {Sample} < {Min}, skipping (insufficient data)",
                regime.SampleSize, MinSampleSize);
            return;
        }

        // Position-based metrics (win rate breakdown) — používáme pro decision threshold tuning.
        var positionStats = await ComputePositionStatsAsync(db, ct);

        var suggestions = ComputeSuggestions(regime, positionStats);

        int applied = 0, suggested = 0;
        foreach (var s in suggestions)
        {
            if (ct.IsCancellationRequested) break;
            var current = await _settings.GetAsync(s.Key, s.DefaultValue, ct);
            if (Math.Abs(s.Value - current) < s.MinChangeDelta) continue;

            if (SuggestOnly)
            {
                // Log suggestion bez aplikace.
                _logger.LogInformation(
                    "💡 SUGGESTION {Key}: current={Current} → suggested={New} (rationale: {Rationale})",
                    s.Key, current, s.Value, s.Rationale);
                // Insert do history s source="suggested" pro audit trail.
                await LogSuggestionAsync(db, s, current, regime.Id, ct);
                suggested++;
            }
            else
            {
                await _settings.SetAsync(
                    s.Key, s.Value, "auto", s.Rationale, regime.Id,
                    sampleSize: regime.SampleSize,
                    rollingWindowHours: CalibrationWindowHours,
                    ct: ct);
                applied++;
            }
        }

        _logger.LogInformation("AdaptiveCalibrator tick: {Suggested} suggested, {Applied} applied (total candidates {Total})",
            suggested, applied, suggestions.Count);
    }

    private static async Task LogSuggestionAsync(
        TradingDbContext db, Suggestion s, decimal current, long snapshotId, CancellationToken ct)
    {
        db.AdaptiveSettingHistory.Add(new AdaptiveSettingHistoryEntity
        {
            Key = s.Key,
            OldValue = current,
            NewValue = s.Value,
            Source = "suggested",
            ChangedAtUtc = DateTime.UtcNow,
            MarketRegimeSnapshotId = snapshotId,
            Rationale = s.Rationale
        });
        await db.SaveChangesAsync(ct);
    }

    private async Task<PositionStats> ComputePositionStatsAsync(TradingDbContext db, CancellationToken ct)
    {
        var since = DateTime.UtcNow.AddHours(-CalibrationWindowHours * 7); // 7d look-back pro position win rates (víc dat)
        var rows = await (from p in db.Positions
                          join d in db.DecisionLogs on p.DecisionLogId equals d.Id
                          where p.ClosedAtUtc != null && p.ClosedAtUtc >= since
                          select new { d.FinalScore, p.RealizedPnLUsd }).ToListAsync(ct);

        if (rows.Count == 0)
            return new PositionStats(BestScoreBucket: 75, ClosedCount: 0, AvgWinRate: 0);

        // Najdi nejnižší score bucket s win rate ≥ 50% (sufficient sample = ≥ 5 closed v bucketu).
        // Fallback: pokud žádný bucket nemá ≥50%, return 75 (default).
        int? bestBucket = null;
        foreach (var bucketMin in new[] { 60, 65, 70, 75, 80, 85, 90, 95, 100 })
        {
            var bucket = rows.Where(r => r.FinalScore >= bucketMin && r.FinalScore < bucketMin + 5).ToList();
            if (bucket.Count < 5) continue;
            var winRate = bucket.Count(r => r.RealizedPnLUsd > 0) * 100.0 / bucket.Count;
            if (winRate >= 50.0) { bestBucket = bucketMin; break; }
        }

        var allWinRate = rows.Count > 0 ? rows.Count(r => r.RealizedPnLUsd > 0) * 100.0 / rows.Count : 0.0;
        return new PositionStats(BestScoreBucket: bestBucket ?? 75, ClosedCount: rows.Count, AvgWinRate: allWinRate);
    }

    private static List<Suggestion> ComputeSuggestions(MarketRegimeSnapshotEntity r, PositionStats ps)
    {
        var list = new List<Suggestion>();

        // === V4 backtest pump/dump thresholds ===
        // Pump = max(15%, P50 peak_multi × 0.7 jako % delta od 1.0)
        // Idea: pokud P50 peak je 1.4×, threshold +30% nikdy netriggeruje. Threshold = (P50-1)×0.7×100.
        if (r.PeakMultiP50 > 1m)
        {
            var pump = Math.Max(15m, Math.Round((r.PeakMultiP50 - 1m) * 0.7m * 100m, 0));
            list.Add(new Suggestion(
                AdaptiveSettingKeys.PumpThresholdPct, pump, 30m, MinChangeDelta: 5m,
                $"P50 peak {r.PeakMultiP50:0.00}× → pump threshold = (P50-1)×0.7×100"));
        }

        // === TP ladder — kalibrované na P50/P75/P90 peaks ===
        if (r.PeakMultiP50 > 1.05m)
        {
            list.Add(new Suggestion(
                AdaptiveSettingKeys.Tp1Multi, Math.Round(r.PeakMultiP50, 2), 1.5m, MinChangeDelta: 0.1m,
                $"TP1 = P50 peak {r.PeakMultiP50:0.00}× (typický úspěšný outcome)"));
        }
        if (r.PeakMultiP75 > 1.5m)
        {
            list.Add(new Suggestion(
                AdaptiveSettingKeys.Tp2Multi, Math.Round(r.PeakMultiP75, 2), 2.5m, MinChangeDelta: 0.1m,
                $"TP2 = P75 peak {r.PeakMultiP75:0.00}× (top kvartil)"));
        }
        if (r.PeakMultiP90 > 2m)
        {
            list.Add(new Suggestion(
                AdaptiveSettingKeys.Tp3Multi, Math.Round(r.PeakMultiP90, 2), 5m, MinChangeDelta: 0.5m,
                $"TP3 = P90 peak {r.PeakMultiP90:0.00}× (top decil)"));
        }

        // === Decision threshold — based on win rate breakdown ===
        if (ps.ClosedCount >= 20)
        {
            list.Add(new Suggestion(
                AdaptiveSettingKeys.MinFinalScoreForAutoBuy, ps.BestScoreBucket, 75m, MinChangeDelta: 5m,
                $"Best win-rate bucket = {ps.BestScoreBucket}+ (≥50% wins z {ps.ClosedCount} closed pozic)"));
        }

        return list;
    }

    private sealed record Suggestion(
        string Key,
        decimal Value,
        decimal DefaultValue,
        decimal MinChangeDelta,  // ignoruj suggestion pokud změna < tento threshold
        string Rationale);

    private sealed record PositionStats(int BestScoreBucket, int ClosedCount, double AvgWinRate);
}
