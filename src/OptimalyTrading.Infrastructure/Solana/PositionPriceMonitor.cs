using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Phase 8.8 event-driven exits — proper fix pro Phase 8.7 #4 (1min/5s polling miss peaks).
///
/// Architektura: subscribuje broadcast z <see cref="ITokenTradeStream"/>. Drží in-memory state
/// per open pozice (loaded ze startupu + periodic 10s sync s DB). Při každém trade pro sledovaný
/// mint okamžitě:
///  1. Update peakMc / currentMc lokálně
///  2. Check TP1/TP2/TP3/Trail/SL/time-exit thresholds
///  3. Fire SellAsync přes IExecutionService instantně (sub-second)
///
/// Single-owner: ExecutionWorker.UpdateOpenPositionsAsync byl odstraněn (Phase 8.8). Race-free.
/// AutoBuy zůstává v ExecutionWorker.
///
/// Coverage: pozice musí mít mint v PumpPortalTradeStream active subscription (V4SubscriptionManager
/// to garantuje pro live scoring path; backfill-ed historical positions po restartu re-subscribuji).
/// </summary>
public sealed class PositionPriceMonitor : BackgroundService
{
    // === Adaptive thresholds (defaults když cache miss) ===
    private const decimal Tp1MultiDefault = 1.5m;
    private const decimal Tp2MultiDefault = 2.5m;
    private const decimal Tp3MultiDefault = 5m;
    private const decimal SlMultiDefault = 0.5m;
    private const decimal TrailActivationDefault = 1.5m;
    private const decimal TrailDrawdownDefault = 0.7m;
    private const decimal MaxHoldHoursDefault = 4m;
    private const decimal TimeExitMinPeakDefault = 1.2m;

    private static readonly TimeSpan SyncInterval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(20);

    private readonly ITokenTradeStream _stream;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IAdaptiveSettingsService _settings;
    private readonly ILogger<PositionPriceMonitor> _logger;

    private readonly ConcurrentDictionary<string, MonitoredPosition> _positions = new(StringComparer.Ordinal);
    private DateTime _lastSyncAtUtc = DateTime.MinValue;
    private long _exitsFired;
    private long _tradesProcessed;

    private decimal Tp1Multi => _settings.GetCached(AdaptiveSettingKeys.Tp1Multi, Tp1MultiDefault);
    private decimal Tp2Multi => _settings.GetCached(AdaptiveSettingKeys.Tp2Multi, Tp2MultiDefault);
    private decimal Tp3Multi => _settings.GetCached(AdaptiveSettingKeys.Tp3Multi, Tp3MultiDefault);
    private decimal SlMulti => _settings.GetCached(AdaptiveSettingKeys.SlMulti, SlMultiDefault);
    private decimal TrailActivationMulti => _settings.GetCached(AdaptiveSettingKeys.TrailActivationMulti, TrailActivationDefault);
    private decimal TrailDrawdownMulti => _settings.GetCached(AdaptiveSettingKeys.TrailDrawdownMulti, TrailDrawdownDefault);
    private TimeSpan MaxHoldDuration => TimeSpan.FromHours((double)_settings.GetCached(AdaptiveSettingKeys.MaxHoldHours, MaxHoldHoursDefault));
    private decimal TimeExitMinPeak => _settings.GetCached(AdaptiveSettingKeys.TimeExitMinPeak, TimeExitMinPeakDefault);

    public PositionPriceMonitor(
        ITokenTradeStream stream,
        IServiceScopeFactory scopeFactory,
        IAdaptiveSettingsService settings,
        ILogger<PositionPriceMonitor> logger)
    {
        _stream = stream;
        _scopeFactory = scopeFactory;
        _settings = settings;
        _logger = logger;
    }

    public int MonitoredCount => _positions.Count;
    public long ExitsFired => Interlocked.Read(ref _exitsFired);
    public long TradesProcessed => Interlocked.Read(ref _tradesProcessed);

    private sealed class MonitoredPosition
    {
        public long Id;
        public string Mint = "";
        public decimal EntryMc;
        public decimal PeakMc;
        public decimal CurrentMc;
        public bool Tp1Hit;
        public bool Tp2Hit;
        public bool Tp3Hit;
        public bool StopLossHit;
        public DateTime EntryAtUtc;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("PositionPriceMonitor starting (event-driven exits via TradeStream broadcast)");

        try { await Task.Delay(InitialDelay, stoppingToken); }
        catch (OperationCanceledException) { return; }

        // Pre-warm adaptive cache (fix #8 z Phase 8.7).
        await PreWarmCacheAsync(stoppingToken);

        // Initial load — všechny aktuálně Open pozice do in-memory state.
        try { await SyncPositionsFromDbAsync(stoppingToken); }
        catch (Exception ex) { _logger.LogError(ex, "Initial position sync failed"); }
        _lastSyncAtUtc = DateTime.UtcNow;

        // Phase 8.8 paralelní sync task — nezávislý na trade arrival.
        // Důvod: cold mints (žádný trade v subscription) by jinak nikdy nedostali sync/exit check.
        var syncTask = RunSyncLoopAsync(stoppingToken);
        var streamTask = RunStreamLoopAsync(stoppingToken);

        try
        {
            await Task.WhenAny(syncTask, streamTask);
        }
        catch (OperationCanceledException) { /* shutdown */ }

        _logger.LogInformation("PositionPriceMonitor stopped (trades={Trades}, exits={Exits}, monitored={Mon})",
            TradesProcessed, ExitsFired, MonitoredCount);
    }

    private async Task RunSyncLoopAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Task.Delay(SyncInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }

            try
            {
                await SyncPositionsFromDbAsync(stoppingToken);
                _lastSyncAtUtc = DateTime.UtcNow;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "PositionPriceMonitor sync loop failed"); }
        }
    }

    private async Task RunStreamLoopAsync(CancellationToken stoppingToken)
    {
        try
        {
            await foreach (var trade in _stream.SubscribeAsync(stoppingToken))
            {
                if (stoppingToken.IsCancellationRequested) break;

                Interlocked.Increment(ref _tradesProcessed);

                if (trade.MarketCapSol <= 0) continue;
                if (!_positions.TryGetValue(trade.Mint, out var state)) continue;

                try
                {
                    await ProcessTradeAsync(state, trade, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "PositionPriceMonitor process trade failed: mint={Mint} pos={Id}",
                        state.Mint, state.Id);
                }
            }
        }
        catch (OperationCanceledException) { /* shutdown */ }
    }

    private async Task PreWarmCacheAsync(CancellationToken ct)
    {
        try
        {
            var keys = new[]
            {
                AdaptiveSettingKeys.Tp1Multi, AdaptiveSettingKeys.Tp2Multi, AdaptiveSettingKeys.Tp3Multi,
                AdaptiveSettingKeys.SlMulti, AdaptiveSettingKeys.TrailActivationMulti,
                AdaptiveSettingKeys.TrailDrawdownMulti, AdaptiveSettingKeys.MaxHoldHours,
                AdaptiveSettingKeys.TimeExitMinPeak
            };
            foreach (var k in keys) await _settings.GetAsync(k, 0m, ct);
            _logger.LogInformation("PositionPriceMonitor pre-warmed adaptive cache for {Count} keys", keys.Length);
        }
        catch (Exception ex) { _logger.LogWarning(ex, "PositionPriceMonitor cache pre-warm failed"); }
    }

    private async Task SyncPositionsFromDbAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var repo = scope.ServiceProvider.GetRequiredService<IPositionRepository>();
        var db = scope.ServiceProvider.GetRequiredService<Persistence.TradingDbContext>();
        var executor = scope.ServiceProvider.GetRequiredService<IExecutionService>();
        var open = await repo.GetOpenAsync(ct);

        var openMints = new HashSet<string>(open.Select(p => p.Mint), StringComparer.Ordinal);

        // Add / update existing.
        foreach (var p in open)
        {
            _positions.AddOrUpdate(p.Mint,
                addValueFactory: _ => Map(p),
                updateValueFactory: (_, existing) => RefreshFlagsAndPeak(existing, p));
        }

        // Remove closed.
        foreach (var key in _positions.Keys.ToList())
        {
            if (!openMints.Contains(key))
            {
                _positions.TryRemove(key, out _);
            }
        }

        if (_positions.IsEmpty) return;

        // Phase 8.8 polling fallback: pro cold mints (žádný recent trade v TradeStream subscription)
        // poll latest market cap z token_trades since EntryAtUtc + run exit check. Jinak by staré
        // pozice cyklily forever bez exit.
        var mints = _positions.Keys.ToList();
        var minEntry = _positions.Values.Min(p => p.EntryAtUtc);

        var latestTrades = await db.TokenTrades
            .AsNoTracking()
            .Where(t => mints.Contains(t.Mint) && t.MarketCapSol > 0 && t.ReceivedAtUtc >= minEntry)
            .GroupBy(t => t.Mint)
            .Select(g => new
            {
                Mint = g.Key,
                LatestMc = g.OrderByDescending(t => t.ReceivedAtUtc).First().MarketCapSol,
                MaxMc = g.Max(t => t.MarketCapSol),
                LatestAt = g.Max(t => t.ReceivedAtUtc)
            })
            .ToDictionaryAsync(x => x.Mint, ct);

        var checkedCount = 0;
        var firedBefore = ExitsFired;
        foreach (var (mint, state) in _positions.ToArray())
        {
            if (!latestTrades.TryGetValue(mint, out var t)) continue;

            // Filter trades since EntryAtUtc (per-mint — coarse filter byl minEntry).
            if (t.LatestAt < state.EntryAtUtc) continue;

            state.CurrentMc = t.LatestMc;
            if (t.MaxMc > state.PeakMc) state.PeakMc = t.MaxMc;

            checkedCount++;
            await CheckAndFireExitAsync(state, repo, executor, ct);
        }
        var firedNow = ExitsFired - firedBefore;
        _logger.LogInformation("PositionPriceMonitor sync: {Open} open, {Checked} checked, {Fired} exits fired",
            _positions.Count, checkedCount, firedNow);
    }

    private async Task CheckAndFireExitAsync(MonitoredPosition state, IPositionRepository repo, IExecutionService executor, CancellationToken ct)
    {
        if (state.EntryMc <= 0) return;
        var multi = state.CurrentMc / state.EntryMc;
        var peakMulti = state.PeakMc / state.EntryMc;

        var (reason, pctToSell, setTp1, setTp2, setTp3, setSl) = DecideExit(state, multi, peakMulti);
        if (reason == null) return;

        var pos = await repo.GetByMintAsync(state.Mint, ct);
        if (pos == null || pos.Status != (int)PositionStatus.Open)
        {
            _positions.TryRemove(state.Mint, out _);
            return;
        }

        // Race-protection: !flag check.
        if ((setTp1 && pos.TakeProfit1Hit) || (setTp2 && pos.TakeProfit2Hit) ||
            (setTp3 && pos.TakeProfit3Hit) || (setSl && pos.StopLossHit))
        {
            state.Tp1Hit = pos.TakeProfit1Hit;
            state.Tp2Hit = pos.TakeProfit2Hit;
            state.Tp3Hit = pos.TakeProfit3Hit;
            state.StopLossHit = pos.StopLossHit;
            return;
        }

        pos.CurrentMarketCapSol = state.CurrentMc;
        pos.PeakMarketCapSol = state.PeakMc;
        if (setTp1) pos.TakeProfit1Hit = true;
        if (setTp2) pos.TakeProfit2Hit = true;
        if (setTp3) pos.TakeProfit3Hit = true;
        if (setSl) pos.StopLossHit = true;

        await repo.UpdateAsync(pos, ct);
        await executor.SellAsync(pos, pctToSell, reason, ct);
        Interlocked.Increment(ref _exitsFired);

        state.Tp1Hit = pos.TakeProfit1Hit;
        state.Tp2Hit = pos.TakeProfit2Hit;
        state.Tp3Hit = pos.TakeProfit3Hit;
        state.StopLossHit = pos.StopLossHit;

        if (pos.Status != (int)PositionStatus.Open)
        {
            _positions.TryRemove(state.Mint, out _);
        }
    }

    private static MonitoredPosition Map(PositionEntity p) => new()
    {
        Id = p.Id,
        Mint = p.Mint,
        EntryMc = p.EntryMarketCapSol,
        PeakMc = p.PeakMarketCapSol > 0 ? p.PeakMarketCapSol : p.EntryMarketCapSol,
        CurrentMc = p.CurrentMarketCapSol > 0 ? p.CurrentMarketCapSol : p.EntryMarketCapSol,
        Tp1Hit = p.TakeProfit1Hit,
        Tp2Hit = p.TakeProfit2Hit,
        Tp3Hit = p.TakeProfit3Hit,
        StopLossHit = p.StopLossHit,
        EntryAtUtc = p.EntryAtUtc
    };

    private static MonitoredPosition RefreshFlagsAndPeak(MonitoredPosition existing, PositionEntity p)
    {
        // Sync flags z DB (mohli být modifikovány externe, např. AdaptiveCalibrator hypothetically).
        existing.Tp1Hit = p.TakeProfit1Hit;
        existing.Tp2Hit = p.TakeProfit2Hit;
        existing.Tp3Hit = p.TakeProfit3Hit;
        existing.StopLossHit = p.StopLossHit;
        // Peak — vezmi maximum (pokud DB má vyšší kvůli external update).
        existing.PeakMc = Math.Max(existing.PeakMc, p.PeakMarketCapSol);
        return existing;
    }

    private async Task ProcessTradeAsync(MonitoredPosition state, TokenTradeEntity trade, CancellationToken ct)
    {
        // Update local price state — peakMc je SINCE EntryAtUtc (TradeStream broadcast = post-entry).
        state.CurrentMc = trade.MarketCapSol;
        if (trade.MarketCapSol > state.PeakMc) state.PeakMc = trade.MarketCapSol;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var repo = scope.ServiceProvider.GetRequiredService<IPositionRepository>();
        var executor = scope.ServiceProvider.GetRequiredService<IExecutionService>();
        await CheckAndFireExitAsync(state, repo, executor, ct);
    }

    private (string? Reason, decimal Pct, bool SetTp1, bool SetTp2, bool SetTp3, bool SetSl) DecideExit(
        MonitoredPosition state, decimal multi, decimal peakMulti)
    {
        // Trail-exit (priority highest — chrání profit z peaku).
        if (peakMulti >= TrailActivationMulti && !state.StopLossHit)
        {
            var trailFloor = peakMulti * TrailDrawdownMulti;
            if (multi <= trailFloor)
            {
                return ($"trail-exit {multi:0.00}× (peak {peakMulti:0.00}× × drawdown {TrailDrawdownMulti:0.00})",
                    PercentToSellRemaining(state), false, false, false, true);
            }
        }

        // Static SL (pro pozice co nikdy nedosáhly trail aktivace).
        if (multi <= SlMulti && !state.StopLossHit)
        {
            return ($"stop-loss {multi:0.00}×",
                PercentToSellRemaining(state), false, false, false, true);
        }

        // TP ladder.
        if (peakMulti >= Tp3Multi && !state.Tp3Hit)
        {
            return ($"TP3 {peakMulti:0.00}× peak",
                PercentToSellRemaining(state), false, false, true, false);
        }
        if (peakMulti >= Tp2Multi && !state.Tp2Hit)
        {
            return ($"TP2 {peakMulti:0.00}× peak", 33m, false, true, false, false);
        }
        if (peakMulti >= Tp1Multi && !state.Tp1Hit)
        {
            return ($"TP1 {peakMulti:0.00}× peak", 33m, true, false, false, false);
        }

        // Time-exit (drží > MaxHoldDuration s peak < TimeExitMinPeak).
        var heldFor = DateTime.UtcNow - state.EntryAtUtc;
        if (heldFor > MaxHoldDuration && peakMulti < TimeExitMinPeak && !state.StopLossHit)
        {
            return ($"time-exit {heldFor.TotalHours:0.0}h peak={peakMulti:0.00}×",
                PercentToSellRemaining(state), false, false, false, true);
        }

        return (null, 0, false, false, false, false);
    }

    private static decimal PercentToSellRemaining(MonitoredPosition s)
    {
        var soldPct = (s.Tp1Hit ? 33m : 0m) + (s.Tp2Hit ? 33m : 0m) + (s.Tp3Hit ? 34m : 0m);
        return Math.Max(0m, 100m - soldPct);
    }
}
