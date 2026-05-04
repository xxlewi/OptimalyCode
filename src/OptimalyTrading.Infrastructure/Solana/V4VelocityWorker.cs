using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// V4 Velocity worker — periodicky (default 30s) iteruje LRU pool tracked mints
/// a spočítá V4 score z token_trades hypertable.
///
/// Diff oproti V1-V3: kontinuální monitoring (snapshot loop), ne single-shot po V3 PASS.
/// Auto-unsubscribe expired mints (po V4TrackingWindowMinutes).
/// </summary>
public sealed class V4VelocityWorker : BackgroundService
{
    private readonly IV4SubscriptionManager _subscriptionManager;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<V4VelocityWorker> _logger;
    private readonly TimeSpan _interval;
    private readonly int _bootstrapMinV3Score;

    public V4VelocityWorker(
        IV4SubscriptionManager subscriptionManager,
        IServiceScopeFactory scopeFactory,
        ILogger<V4VelocityWorker> logger,
        IOptions<SolanaOptions> options)
    {
        _subscriptionManager = subscriptionManager;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _interval = TimeSpan.FromSeconds(Math.Max(5, options.Value.V4WorkerIntervalSeconds));
        _bootstrapMinV3Score = options.Value.V4MinV3Score;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("V4VelocityWorker starting, interval={Interval}s", _interval.TotalSeconds);

        // Initial settle delay — počkáme než PumpPortalTradeStream connectne + první trades dorazí.
        try { await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken); }
        catch (OperationCanceledException) { return; }

        // Bootstrap: po startu znovu subscribe nedávné V3 PASS tokeny (last 30 min).
        // Po restartu V4SubscriptionManager je prázdný; bez bootstrap by se naplnil až
        // novými V3 PASS, ztráta tracking pro recent kandidáty.
        await BootstrapFromRecentV3Async(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "V4VelocityWorker tick failed");
            }

            try { await Task.Delay(_interval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }

        _logger.LogInformation("V4VelocityWorker stopping");
    }

    private async Task TickAsync(CancellationToken ct)
    {
        // 1) Auto-unsubscribe expired mints (past tracking window).
        var expired = _subscriptionManager.GetExpiredMints();
        foreach (var mint in expired)
        {
            await _subscriptionManager.UnsubscribeAsync(mint, ct);
        }

        // 2) Snapshot tracked mints + compute V4 score per mint.
        var tracked = _subscriptionManager.GetTrackedMints();
        if (tracked.Count == 0) return;

        _logger.LogDebug("V4 tick: {Count} tracked mints, {Expired} expired", tracked.Count, expired.Count);

        foreach (var mint in tracked)
        {
            if (ct.IsCancellationRequested) break;

            try
            {
                await ProcessMintAsync(mint, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "V4 check failed for mint {Mint}", mint);
            }
        }
    }

    /// <summary>
    /// Bootstrap subscriptions z DB: vezme top N V3 PASS tokeny za posledních 30 min
    /// a začne je sledovat. Po restartu by jinak V4 LRU pool zůstal prázdný.
    /// </summary>
    private async Task BootstrapFromRecentV3Async(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var v3Repo = scope.ServiceProvider.GetRequiredService<IV3HoldersRepository>();
            var recent = await v3Repo.GetRecentAsync(50, ct);

            // Filter — V3 score >= bootstrapMinV3Score, klient by jinak ignoroval.
            // Recent V3 ≤ 30 min → still relevant pro tracking.
            var cutoff = DateTime.UtcNow.AddMinutes(-30);
            var candidates = recent
                .Where(c => c.Score >= _bootstrapMinV3Score && c.CheckedAtUtc >= cutoff)
                .Select(c => c.Mint)
                .Distinct()
                .Take(_subscriptionManager.MaxCapacity / 2) // half capacity, zbytek pro nové
                .ToList();

            if (candidates.Count == 0)
            {
                _logger.LogInformation("V4 bootstrap: žádné recent V3 PASS tokeny za posledních 30 min");
                return;
            }

            foreach (var mint in candidates)
            {
                if (ct.IsCancellationRequested) break;
                await _subscriptionManager.SubscribeAsync(mint, ct);
            }

            _logger.LogInformation("V4 bootstrap: subscribed {Count} recent V3 PASS tokenů (score>={Min})",
                candidates.Count, _bootstrapMinV3Score);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "V4 bootstrap selhalo, pokračuji bez bootstrapu");
        }
    }

    private async Task ProcessMintAsync(string mint, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IV4VelocityService>();
        var repo = scope.ServiceProvider.GetRequiredService<IV4VelocityRepository>();

        var result = await service.CheckAsync(mint, ct);

        var entity = new V4VelocityCheckEntity
        {
            Mint = result.Mint,
            CheckedAtUtc = result.CheckedAtUtc,
            TradeCount5m = result.TradeCount5m,
            BuySol5m = result.BuySol5m,
            SellSol5m = result.SellSol5m,
            BuySellRatio5m = result.BuySellRatio5m,
            UniqueBuyers5m = result.UniqueBuyers5m,
            UniqueSellers5m = result.UniqueSellers5m,
            TradesPerMinute5m = result.TradesPerMinute5m,
            BuyerAcceleration = result.BuyerAcceleration,
            SolInflowTrend = result.SolInflowTrend,
            Score = result.Score,
            Signal = (int)result.Signal,
            Notes = result.Notes,
            DurationMs = result.DurationMs,
            MarketCapSolAtCheck = result.MarketCapSolAtCheck,
            SmartBuyersCount5m = result.SmartBuyersCount5m,
            WhaleBuyersCount5m = result.WhaleBuysCount5m,
            SniperBuyersCount5m = result.SniperBuyersCount5m,
            DeveloperBuyersCount5m = result.DeveloperBuyersCount5m,
            AvgBuyTradeSizeSol = result.AvgBuyTradeSizeSol,
            BigTradesCount5m = result.BigTradesCount,
            WashTradingDetected = result.WashTradingDetected
        };

        await repo.AddAsync(entity, ct);

        _logger.LogInformation("V4 score={Score} mint={Mint} trades={Tr} buy/sell={R:0.00} tpm={Tpm:0.0} buyAccel={BA:0.00} inflow={IF:0.00} signal={Sig} dur={Dur}ms",
            result.Score, mint, result.TradeCount5m, result.BuySellRatio5m,
            result.TradesPerMinute5m, result.BuyerAcceleration, result.SolInflowTrend,
            (int)result.Signal, result.DurationMs);
    }
}
