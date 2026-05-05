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
    private readonly int _safeAutoApplyMinSampleSize;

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
        _safeAutoApplyMinSampleSize = options.Value.AdaptiveAutoApplySafeMinSampleSize;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("AdaptiveCalibrator starting, tick={Min}min, window={H}h, autoApply={Mode}, safeAutoMinSample={SafeMin}",
            TickInterval.TotalMinutes, CalibrationWindowHours, _autoApplyEnabled, _safeAutoApplyMinSampleSize);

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

        // Health check: porovnat aktuální regime s tím v okamžiku posledního setting change.
        // Nenavrhuje rollback (zatím), jen loguje warning + zapíše do history s source="health-warning".
        await RunHealthCheckAsync(db, regimeRepo, ct);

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

        int applied = 0, suggested = 0, safeAutoApplied = 0, dependencyRejected = 0;

        // Closure pro dependency lookup (current value of any key, with fallback default).
        decimal GetCurrent(string key, decimal defaultVal) => _settings.GetCached(key, defaultVal);

        foreach (var s in suggestions)
        {
            if (ct.IsCancellationRequested) break;
            var current = await _settings.GetAsync(s.Key, s.DefaultValue, ct);
            if (Math.Abs(s.Value - current) < s.MinChangeDelta) continue;

            // Dependency check (TP1 < TP2 < TP3, SL < 1, atd.). Rejection = silent skip s logem.
            var (depOk, depReason) = AdaptiveSettingBounds.ValidateDependencies(s.Key, s.Value, GetCurrent);
            if (!depOk)
            {
                _logger.LogInformation("⊘ Dependency reject {Key}: {Reason}", s.Key, depReason);
                dependencyRejected++;
                continue;
            }

            // Decision tree:
            //  AdaptiveAutoApplyEnabled=true                 → vždy auto-apply (po SetAsync bounds)
            //  AdaptiveAutoApplySafeMinSampleSize > 0
            //    AND sample ≥ threshold
            //    AND bounds OK                               → safe auto-apply
            //  jinak                                         → suggest-only
            var (boundsOk, _) = AdaptiveSettingBounds.Validate(s.Key, s.Value, current);
            var safeAutoEligible = !_autoApplyEnabled
                                && _safeAutoApplyMinSampleSize > 0
                                && regime.SampleSize >= _safeAutoApplyMinSampleSize
                                && boundsOk;

            if (_autoApplyEnabled || safeAutoEligible)
            {
                var rationale = safeAutoEligible
                    ? $"safe-auto-applied (sample {regime.SampleSize} ≥ {_safeAutoApplyMinSampleSize}): {s.Rationale}"
                    : s.Rationale;
                await _settings.SetAsync(
                    s.Key, s.Value, "auto", rationale, regime.Id,
                    sampleSize: regime.SampleSize,
                    rollingWindowHours: CalibrationWindowHours,
                    ct: ct);
                if (safeAutoEligible) safeAutoApplied++;
                else applied++;
            }
            else
            {
                // Log suggestion bez aplikace.
                _logger.LogInformation(
                    "💡 SUGGESTION {Key}: current={Current} → suggested={New} (rationale: {Rationale})",
                    s.Key, current, s.Value, s.Rationale);
                // Insert do history s source="suggested" pro audit trail.
                await LogSuggestionAsync(db, s, current, regime.Id, ct);
                suggested++;
            }
        }

        _logger.LogInformation("AdaptiveCalibrator tick: {Suggested} suggested, {SafeAuto} safe-auto, {Applied} full-auto, {DepRej} dep-rejected (total candidates {Total})",
            suggested, safeAutoApplied, applied, dependencyRejected, suggestions.Count);
    }

    /// <summary>
    /// Health check: pro každou setting změnu z posledních 1-2h porovnej regime tehdy vs teď.
    /// Pokud pump rate spadla &gt;50% nebo win rate &gt;30% → log warning + history record.
    /// Auto-rollback je zatím vypnutý (manuální Reset přes UI).
    /// </summary>
    private async Task RunHealthCheckAsync(TradingDbContext db, IMarketRegimeRepository regimeRepo, CancellationToken ct)
    {
        var twoHoursAgo = DateTime.UtcNow.AddHours(-2);
        var oneHourAgo = DateTime.UtcNow.AddHours(-1);

        // Recent applied changes (auto / manual / safe-auto z posledních 2h).
        var recentChanges = await db.AdaptiveSettingHistory
            .Where(h => h.ChangedAtUtc >= twoHoursAgo
                     && h.ChangedAtUtc <= oneHourAgo  // aspoň 1h od změny aby outcome dorost
                     && (h.Source == "auto" || h.Source == "manual"))
            .OrderByDescending(h => h.ChangedAtUtc)
            .Take(20)
            .ToListAsync(ct);

        if (recentChanges.Count == 0) return;

        var currentRegime = await regimeRepo.GetLatestAsync(CalibrationWindowHours, ct);
        if (currentRegime == null) return;

        foreach (var change in recentChanges)
        {
            // Skip pokud už máme health warning pro tuhle změnu.
            var alreadyWarned = await db.AdaptiveSettingHistory.AnyAsync(
                h => h.Key == change.Key
                  && h.Source == "health-warning"
                  && h.ChangedAtUtc > change.ChangedAtUtc,
                ct);
            if (alreadyWarned) continue;

            // Najdi regime snapshot (24h window) co existoval okolo change.ChangedAtUtc.
            var baseline = await db.MarketRegimeSnapshots
                .Where(s => s.WindowHours == CalibrationWindowHours && s.SnapshotAtUtc <= change.ChangedAtUtc)
                .OrderByDescending(s => s.SnapshotAtUtc)
                .FirstOrDefaultAsync(ct);
            if (baseline == null) continue;

            // Compare: pump rate degradation or win rate degradation
            var pumpDegradePct = baseline.PumpRatePct > 0m
                ? (baseline.PumpRatePct - currentRegime.PumpRatePct) / baseline.PumpRatePct * 100m
                : 0m;
            var winDegradePct = baseline.PositionWinRatePct > 0m
                ? (baseline.PositionWinRatePct - currentRegime.PositionWinRatePct) / baseline.PositionWinRatePct * 100m
                : 0m;

            if (pumpDegradePct >= 50m || winDegradePct >= 30m)
            {
                var rationale = $"⚠ HEALTH WARNING: po změně {change.Key}={change.NewValue} (před {(DateTime.UtcNow - change.ChangedAtUtc).TotalMinutes:0}min) " +
                                $"pump rate {baseline.PumpRatePct:0.00}% → {currentRegime.PumpRatePct:0.00}% (Δ −{pumpDegradePct:0}%), " +
                                $"win rate {baseline.PositionWinRatePct:0}% → {currentRegime.PositionWinRatePct:0}% (Δ −{winDegradePct:0}%). " +
                                "Manual review v /adaptive doporučen (Reset → fallback na default).";

                _logger.LogWarning("{Rationale}", rationale);

                db.AdaptiveSettingHistory.Add(new AdaptiveSettingHistoryEntity
                {
                    Key = change.Key,
                    OldValue = change.OldValue,
                    NewValue = change.NewValue,
                    Source = "health-warning",
                    ChangedAtUtc = DateTime.UtcNow,
                    MarketRegimeSnapshotId = currentRegime.Id,
                    Rationale = rationale
                });
            }
        }

        await db.SaveChangesAsync(ct);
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
        // Pump threshold = (P75 - 1) × 100 × 0.5 — odpovídá "spodní třetině top kvartilu" v % delta.
        // Pokud P75 outcome je 1.6× (+60%), threshold = +30%. Pokud P75=1.2×, threshold = +10%.
        // Floor 10% aby threshold nešel pod tržní šum, ceiling 50% aby zůstal přijatelný.
        if (r.PeakMultiP75 > 1.05m)
        {
            var pump = Math.Clamp(Math.Round((r.PeakMultiP75 - 1m) * 50m, 0), 10m, 50m);
            list.Add(new Suggestion(
                AdaptiveSettingKeys.PumpThresholdPct, pump, 30m, MinChangeDelta: 5m,
                $"Pump threshold ← (P75 outcome {r.PeakMultiP75:0.00}× − 1)×50 = {pump}%"));
        }

        // Dump threshold = symetrický k pump — typicky -30%. Pro vysoce volatilní trh -20%, klidný -40%.
        // Heuristika: pokud dead rate >90%, trh je brutální → tighter dump threshold (-20%).
        if (r.SampleSize >= MinSampleSize)
        {
            var dump = r.DeadDumpRatePct >= 90m ? -20m : (r.DeadDumpRatePct >= 70m ? -25m : -30m);
            list.Add(new Suggestion(
                AdaptiveSettingKeys.DumpThresholdPct, dump, -30m, MinChangeDelta: 5m,
                $"Dump threshold = {dump}% (dead-rate {r.DeadDumpRatePct:0.0}%)"));
        }

        // === TP ladder — P50/P75/P90 outcome multipliers ===
        // Sémantika: "kde končí typický (P50), top kvartil (P75), top decil (P90) výsledek".
        // TP1 (P50) = secure profit kde končí median úspěšný outcome.
        if (r.PeakMultiP50 > 1.05m)
        {
            list.Add(new Suggestion(
                AdaptiveSettingKeys.Tp1Multi, Math.Round(r.PeakMultiP50, 2), 1.5m, MinChangeDelta: 0.1m,
                $"TP1 ← P50 outcome {r.PeakMultiP50:0.00}× (kde končí median úspěšný)"));
        }
        if (r.PeakMultiP75 > 1.5m)
        {
            list.Add(new Suggestion(
                AdaptiveSettingKeys.Tp2Multi, Math.Round(r.PeakMultiP75, 2), 2.5m, MinChangeDelta: 0.1m,
                $"TP2 ← P75 outcome {r.PeakMultiP75:0.00}× (top kvartil)"));
        }
        if (r.PeakMultiP90 > 2m)
        {
            list.Add(new Suggestion(
                AdaptiveSettingKeys.Tp3Multi, Math.Round(r.PeakMultiP90, 2), 5m, MinChangeDelta: 0.5m,
                $"TP3 ← P90 outcome {r.PeakMultiP90:0.00}× (top decil)"));
        }

        // === Stop-loss — kalibrace na empirický avg loss z position outcomes ===
        // Pokud avg SL position prodělala -45%, SL=0.55. Pokud -30%, SL=0.7.
        // Pro teď: pokud dead rate < 50% (lepší trh), SL volnější (0.6); jinak default 0.5.
        if (r.SampleSize >= MinSampleSize)
        {
            var sl = r.DeadDumpRatePct < 50m ? 0.6m : (r.DeadDumpRatePct < 80m ? 0.55m : 0.5m);
            list.Add(new Suggestion(
                AdaptiveSettingKeys.SlMulti, sl, 0.5m, MinChangeDelta: 0.05m,
                $"SL ← {sl}× (dead-rate {r.DeadDumpRatePct:0.0}% → {(r.DeadDumpRatePct < 50m ? "klidný" : "tvrdý")} trh)"));
        }

        // === Time-exit — když P50 outcome je nízké, vyhoď zombie pozice rychleji ===
        // Pokud P50 = 1.0× (median je flat), 4h je moc — vyhoď za 2h.
        // Pokud P50 = 1.5× (median úspěšný), 4-6h pump může pokračovat.
        if (r.PeakMultiP50 > 0m)
        {
            var hours = r.PeakMultiP50 < 1.05m ? 2m : (r.PeakMultiP50 < 1.5m ? 4m : 6m);
            list.Add(new Suggestion(
                AdaptiveSettingKeys.MaxHoldHours, hours, 4m, MinChangeDelta: 0.5m,
                $"Max hold ← {hours}h (P50 outcome {r.PeakMultiP50:0.00}× → {(hours <= 2m ? "krátký zombie cap" : "delší pump tolerance")})"));

            // Time-exit min peak — break-even threshold, kdy pozici držet i přes 4h.
            // Default 1.2 (+20%). Pokud P75 je nízká (1.3×), tolerance vyšší (1.1) aby
            // nestop ze pozic co jsou v rozmezí 0.95-1.20×.
            var minPeak = r.PeakMultiP75 < 1.3m ? 1.1m : 1.2m;
            list.Add(new Suggestion(
                AdaptiveSettingKeys.TimeExitMinPeak, minPeak, 1.2m, MinChangeDelta: 0.05m,
                $"Time-exit min peak ← {minPeak}× (P75 outcome {r.PeakMultiP75:0.00}×)"));
        }

        // === Trailing stop ===
        // Activation = TP1 hodnota (1.5×) — od TP1 nahoru má smysl chránit profit dynamicky.
        // Drawdown = poměr mezi P50 a P75 (jak rychle průměrný outcome ztrácí proti top kvartilu).
        // Pokud P50 = 1.0 a P75 = 1.5, drawdown = 1.0/1.5 = 0.67 → exit když current ≤ 67% peaku.
        // Cap min 0.5 (= -50% z peaku, slušně volné), max 0.85 (= příliš tight, vyrobí false exit).
        if (r.PeakMultiP75 > 1.1m && r.PeakMultiP50 > 0m)
        {
            var trailActivation = Math.Round(Math.Max(1.3m, r.PeakMultiP50), 2);
            list.Add(new Suggestion(
                AdaptiveSettingKeys.TrailActivationMulti, trailActivation, 1.5m, MinChangeDelta: 0.1m,
                $"Trail activation ← max(1.3, P50 outcome {r.PeakMultiP50:0.00}×) = {trailActivation}×"));

            var ratio = r.PeakMultiP50 / r.PeakMultiP75;
            var drawdown = Math.Round(Math.Clamp(ratio, 0.5m, 0.85m), 2);
            list.Add(new Suggestion(
                AdaptiveSettingKeys.TrailDrawdownMulti, drawdown, 0.7m, MinChangeDelta: 0.05m,
                $"Trail drawdown ← P50/P75 = {ratio:0.00} clamped → {drawdown} (exit když current ≤ peak × {drawdown})"));
        }

        // === Decision thresholds — based on win rate breakdown ===
        if (ps.ClosedCount >= 20)
        {
            list.Add(new Suggestion(
                AdaptiveSettingKeys.MinFinalScoreForAutoBuy, ps.BestScoreBucket, 75m, MinChangeDelta: 5m,
                $"Best win-rate bucket = {ps.BestScoreBucket}+ (≥50% wins z {ps.ClosedCount} closed pozic)"));

            // Backfill threshold = autoBuy − 15 (consistent rule)
            list.Add(new Suggestion(
                AdaptiveSettingKeys.MinFinalScoreForBackfill, Math.Max(40, ps.BestScoreBucket - 15),
                60m, MinChangeDelta: 5m,
                $"Backfill ← AutoBuy − 15 = {Math.Max(40, ps.BestScoreBucket - 15)} (širší pro retroaktivní backtest)"));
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
