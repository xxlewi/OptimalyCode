using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Execution worker — periodicky (1 min tick):
///  1. AUTO-BUY: nové StrongBuy/Buy decisions bez ještě otevřené pozice → BUY (DryRun nebo Real)
///  2. UPDATE: existující open positions → spočítej current MC z token_trades, zkontroluj take-profit ladder
///
/// Take-profit ladder per docs/01-DETEKCE/99-scoring-algoritmus.md:
///   5×: prodej 50% (TP1)
///   10×: prodej 25% (TP2)
///   50×: prodej zbytek (TP3)
///   -50%: stop-loss prodej vše (SL)
///
/// Idempotent — pozice je 1:1 per mint, opětovný BUY no-op.
/// </summary>
public sealed class ExecutionWorker : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(2);

    // === DEFAULTS — fallback hodnoty pokud AdaptiveSettings neobsahuje override ===
    // Workery čtou aktuální hodnoty přes _settings.GetCached(key, default).
    // AdaptiveCalibrator (Phase 3) může tyto hodnoty přepsat na základě Market Regime.

    private const decimal DefaultBuySolDefault = 0.05m;
    private const decimal Tp1MultiDefault = 1.5m;
    private const decimal Tp2MultiDefault = 2.5m;
    private const decimal Tp3MultiDefault = 5m;
    private const decimal SlMultiDefault = 0.5m;
    private const decimal MaxHoldHoursDefault = 4m;
    private const decimal TimeExitMinPeakDefault = 1.2m;
    private const int MinFinalScoreForAutoBuyDefault = 75;
    private const int MinFinalScoreForBackfillDefault = 60;
    // Trailing stop: aktivuje se když peak ≥ 1.5×, exitne když current ≤ peak × 0.7.
    // Cíl: zachytit zisk při poklesu z peaku, ne padat až k -50% SL.
    private const decimal TrailActivationDefault = 1.5m;
    private const decimal TrailDrawdownDefault = 0.7m;

    /// <summary>Lookback pro live AutoBuy — decisions z posledních 2h ještě bez pozice.</summary>
    private static readonly TimeSpan AutoBuyLookback = TimeSpan.FromHours(2);

    /// <summary>Jednorázový backfill při startu workeru.</summary>
    private bool _historicalBackfillDone;

    private decimal Tp1Multi => _settings.GetCached(AdaptiveSettingKeys.Tp1Multi, Tp1MultiDefault);
    private decimal Tp2Multi => _settings.GetCached(AdaptiveSettingKeys.Tp2Multi, Tp2MultiDefault);
    private decimal Tp3Multi => _settings.GetCached(AdaptiveSettingKeys.Tp3Multi, Tp3MultiDefault);
    private decimal SlMulti => _settings.GetCached(AdaptiveSettingKeys.SlMulti, SlMultiDefault);
    private TimeSpan MaxHoldDuration => TimeSpan.FromHours((double)_settings.GetCached(AdaptiveSettingKeys.MaxHoldHours, MaxHoldHoursDefault));
    private decimal TimeExitMinPeak => _settings.GetCached(AdaptiveSettingKeys.TimeExitMinPeak, TimeExitMinPeakDefault);
    private int MinFinalScoreForAutoBuy => (int)_settings.GetCached(AdaptiveSettingKeys.MinFinalScoreForAutoBuy, MinFinalScoreForAutoBuyDefault);
    private int MinFinalScoreForBackfill => (int)_settings.GetCached(AdaptiveSettingKeys.MinFinalScoreForBackfill, MinFinalScoreForBackfillDefault);
    private decimal DefaultBuySol => _settings.GetCached(AdaptiveSettingKeys.DefaultBuySol, DefaultBuySolDefault);
    private decimal TrailActivationMulti => _settings.GetCached(AdaptiveSettingKeys.TrailActivationMulti, TrailActivationDefault);
    private decimal TrailDrawdownMulti => _settings.GetCached(AdaptiveSettingKeys.TrailDrawdownMulti, TrailDrawdownDefault);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExecutionWorker> _logger;
    private readonly IAdaptiveSettingsService _settings;
    private readonly bool _autoBuyEnabled;

    public ExecutionWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<SolanaOptions> options,
        IAdaptiveSettingsService settings,
        ILogger<ExecutionWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _settings = settings;
        _autoBuyEnabled = options.Value.ExecutionAutoBuyEnabled;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ExecutionWorker starting, autoBuy={Enabled}, tick={Min}min", _autoBuyEnabled, TickInterval.TotalMinutes);

        try { await Task.Delay(InitialDelay, stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await TickAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "ExecutionWorker tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var positionRepo = scope.ServiceProvider.GetRequiredService<IPositionRepository>();
        var executor = scope.ServiceProvider.GetRequiredService<IExecutionService>();

        if (_autoBuyEnabled)
        {
            // První tick po startu: backfill všech historických decisions co ještě nemají pozici.
            if (!_historicalBackfillDone)
            {
                await BackfillHistoricalDecisionsAsync(db, executor, ct);
                _historicalBackfillDone = true;
            }
            await AutoBuyNewDecisionsAsync(db, positionRepo, executor, ct);
        }

        await UpdateOpenPositionsAsync(db, positionRepo, executor, ct);
    }

    private async Task BackfillHistoricalDecisionsAsync(TradingDbContext db, IExecutionService executor, CancellationToken ct)
    {
        // Backfill používá širší threshold než live AutoBuy — chceme statisticky robustní backtest.
        // Watch bracket (60-74) typicky 4× víc decisions než Buy (75-99) → richer dataset.
        var historicalDecisions = await db.DecisionLogs
            .Where(d => d.FinalScore >= MinFinalScoreForBackfill && d.MarketCapSolAtDecision > 0)
            .OrderBy(d => d.DecidedAtUtc)  // chronologicky kvůli "as-if-live" simulaci
            .ToListAsync(ct);

        if (historicalDecisions.Count == 0) return;

        var existingMints = await db.Positions
            .Select(p => p.Mint)
            .ToListAsync(ct);
        var existingSet = existingMints.ToHashSet();

        var toBackfill = historicalDecisions.Where(d => !existingSet.Contains(d.Mint)).ToList();
        if (toBackfill.Count == 0)
        {
            _logger.LogInformation("Historical backfill: 0 nových (všechna decisions už mají pozici)");
            return;
        }

        _logger.LogInformation("Historical backfill: vytvářím {Count} pozic z historie", toBackfill.Count);
        int created = 0;
        foreach (var d in toBackfill)
        {
            if (ct.IsCancellationRequested) break;
            var pos = await executor.BuyAsync(d, DefaultBuySol, ct);
            if (pos != null) created++;
        }
        _logger.LogInformation("Historical backfill done: {Created} pozic, dohydrouduji TP/SL/time-exit přes update tick", created);
    }

    private async Task AutoBuyNewDecisionsAsync(TradingDbContext db, IPositionRepository positionRepo, IExecutionService executor, CancellationToken ct)
    {
        // Decisions v lookback okně co mají FinalScore ≥ MinFinalScoreForAutoBuy a ještě bez pozice.
        var since = DateTime.UtcNow - AutoBuyLookback;
        var candidates = await db.DecisionLogs
            .Where(d => d.DecidedAtUtc >= since
                     && d.FinalScore >= MinFinalScoreForAutoBuy
                     && d.MarketCapSolAtDecision > 0)
            .OrderByDescending(d => d.DecidedAtUtc)
            .Take(20)
            .ToListAsync(ct);

        if (candidates.Count == 0) return;

        var mints = candidates.Select(c => c.Mint).ToList();
        var withPositions = await db.Positions
            .Where(p => mints.Contains(p.Mint))
            .Select(p => p.Mint)
            .ToListAsync(ct);
        var positionedSet = withPositions.ToHashSet();

        var bought = 0;
        foreach (var d in candidates)
        {
            if (ct.IsCancellationRequested) break;
            if (positionedSet.Contains(d.Mint)) continue;
            var pos = await executor.BuyAsync(d, DefaultBuySol, ct);
            if (pos != null) bought++;
        }

        if (bought > 0)
            _logger.LogInformation("ExecutionWorker auto-buy: {Count} new positions opened", bought);
    }

    private async Task UpdateOpenPositionsAsync(TradingDbContext db, IPositionRepository positionRepo, IExecutionService executor, CancellationToken ct)
    {
        var open = await positionRepo.GetOpenAsync(ct);
        if (open.Count == 0) return;

        var mints = open.Select(p => p.Mint).ToList();
        // Per-mint latest market cap a max market cap od EntryAtUtc.
        var entries = open.ToDictionary(p => p.Mint, p => p.EntryAtUtc);

        var stats = await db.TokenTrades
            .Where(t => mints.Contains(t.Mint) && t.MarketCapSol > 0)
            .GroupBy(t => t.Mint)
            .Select(g => new
            {
                Mint = g.Key,
                LatestMc = g.OrderByDescending(t => t.ReceivedAtUtc).First().MarketCapSol,
                MaxMc = g.Max(t => t.MarketCapSol)
            })
            .ToDictionaryAsync(x => x.Mint, x => x, ct);

        foreach (var pos in open)
        {
            if (ct.IsCancellationRequested) break;
            if (!stats.TryGetValue(pos.Mint, out var s)) continue;

            pos.CurrentMarketCapSol = s.LatestMc;
            pos.PeakMarketCapSol = Math.Max(pos.PeakMarketCapSol, s.MaxMc);

            var multi = pos.EntryMarketCapSol > 0
                ? pos.CurrentMarketCapSol / pos.EntryMarketCapSol
                : 1m;
            var peakMulti = pos.EntryMarketCapSol > 0
                ? pos.PeakMarketCapSol / pos.EntryMarketCapSol
                : 1m;

            // Trailing stop: peak dosáhl aktivačního prahu → chrání profit dynamickým exitem.
            // Drží se jen když peakMulti ≥ TrailActivationMulti, exit kdy current ≤ peakMulti × TrailDrawdownMulti.
            // Příklad: peak 5×, drawdown 0.7 → exit při current ≤ 3.5×. Šetří před static SL=0.5×.
            // Priorita: trail-exit > static SL > TP ladder, protože už jsme byli v profitu.
            if (peakMulti >= TrailActivationMulti && !pos.StopLossHit)
            {
                var trailFloor = peakMulti * TrailDrawdownMulti;
                if (multi <= trailFloor)
                {
                    pos.StopLossHit = true;  // sdílí flag s SL pro UI/closing logic
                    await positionRepo.UpdateAsync(pos, ct);
                    await executor.SellAsync(pos, PercentToSellAtSL(pos),
                        $"trail-exit {multi:0.00}× (peak {peakMulti:0.00}× × drawdown {TrailDrawdownMulti:0.00})", ct);
                    continue;
                }
            }

            // Static stop-loss: pro pozice co nikdy nedosáhly trail aktivace.
            if (multi <= SlMulti && !pos.StopLossHit)
            {
                pos.StopLossHit = true;
                await positionRepo.UpdateAsync(pos, ct);
                await executor.SellAsync(pos, PercentToSellAtSL(pos), $"stop-loss {multi:0.00}×", ct);
                continue;
            }

            // Take-profit ladder (peakMulti = nikdy nezpětně, jen post-fact ladder).
            // Po Phase A+C: 1.5×/2.5×/5× kalibrované pro pump.fun realitu.
            if (peakMulti >= Tp3Multi && !pos.TakeProfit3Hit)
            {
                pos.TakeProfit3Hit = true;
                await positionRepo.UpdateAsync(pos, ct);
                await executor.SellAsync(pos, PercentToSellAtSL(pos), $"TP3 {peakMulti:0.00}× peak", ct);
            }
            else if (peakMulti >= Tp2Multi && !pos.TakeProfit2Hit)
            {
                pos.TakeProfit2Hit = true;
                await positionRepo.UpdateAsync(pos, ct);
                await executor.SellAsync(pos, 33m, $"TP2 {peakMulti:0.00}× peak", ct);
            }
            else if (peakMulti >= Tp1Multi && !pos.TakeProfit1Hit)
            {
                pos.TakeProfit1Hit = true;
                await positionRepo.UpdateAsync(pos, ct);
                await executor.SellAsync(pos, 33m, $"TP1 {peakMulti:0.00}× peak", ct);
            }
            else
            {
                // Time-based exit: pozice drží > 4h a peak < 1.2× → "zombie", close out.
                // Označujeme StopLossHit=true (semantic: forced exit) — UI ukáže 🛑 badge,
                // ale Notes obsahují "time-exit" pro odlišení v reportech.
                var heldFor = DateTime.UtcNow - pos.EntryAtUtc;
                if (heldFor > MaxHoldDuration && peakMulti < TimeExitMinPeak)
                {
                    pos.StopLossHit = true;
                    await positionRepo.UpdateAsync(pos, ct);
                    await executor.SellAsync(pos, PercentToSellAtSL(pos), $"time-exit {heldFor.TotalHours:0.0}h peak={peakMulti:0.00}×", ct);
                }
                else
                {
                    // Jen update current/peak MC bez SELL.
                    await positionRepo.UpdateAsync(pos, ct);
                }
            }
        }
    }

    private static decimal PercentToSellAtSL(PositionEntity pos)
    {
        // Prodej co zbývá (nesoldnuté procenta) — TP1=33%, TP2=33%, TP3=34%.
        var soldPct = (pos.TakeProfit1Hit ? 33m : 0m)
                    + (pos.TakeProfit2Hit ? 33m : 0m)
                    + (pos.TakeProfit3Hit ? 34m : 0m);
        return Math.Max(0m, 100m - soldPct);
    }
}
