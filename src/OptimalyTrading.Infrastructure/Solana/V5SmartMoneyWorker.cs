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
/// V5 Smart Money worker — periodic scan místo queue consumer.
///
/// Důvod: V5 query na token_trades vyžaduje **delay** po V3 PASS — v4 stream
/// musí stihnout posbírat trades. Sériová queue se settle delay × N items
/// by vedla k 100+ minutovému čekání. Místo toho:
///   1. Každé 2 min scan V3 checks 10+ min staré, score ≥ V5MinV3Score
///   2. Skip mints kde už V5 check existuje
///   3. Pro každý kandidát V5 check + uložit
/// </summary>
public sealed class V5SmartMoneyWorker : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(2);
    private static readonly TimeSpan MinAge = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan MaxAge = TimeSpan.FromHours(2);
    private const int BatchSize = 50;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<V5SmartMoneyWorker> _logger;
    private readonly int _v5MinV3Score;

    public V5SmartMoneyWorker(
        IServiceScopeFactory scopeFactory,
        ILogger<V5SmartMoneyWorker> logger,
        IOptions<SolanaOptions> options)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _v5MinV3Score = options.Value.V5MinV3Score;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("V5SmartMoneyWorker starting, scan every {Min}min, age window {MinAge}-{MaxAge}min",
            TickInterval.TotalMinutes, MinAge.TotalMinutes, MaxAge.TotalMinutes);

        // Initial settle — wait for V3/V4 to start producing data.
        try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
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
                _logger.LogError(ex, "V5SmartMoneyWorker tick failed");
            }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var checker = scope.ServiceProvider.GetRequiredService<IV5SmartMoneyService>();
        var repo = scope.ServiceProvider.GetRequiredService<IV5SmartMoneyRepository>();

        var now = DateTime.UtcNow;
        var minTime = now - MaxAge;  // ne příliš staré
        var maxTime = now - MinAge;  // ne příliš čerstvé (musí mít trades)

        // Najdi V3 PASS mints v age window, kde:
        // 1. V5 check ještě neproběhl
        // 2. Token MÁ alespoň 1 trade v token_trades (jinak V5 query 0 hits = waste)
        var v3Candidates = await db.V3HoldersChecks
            .Where(v3 => v3.Score >= _v5MinV3Score
                      && v3.CheckedAtUtc >= minTime
                      && v3.CheckedAtUtc <= maxTime
                      && !db.V5SmartMoneyChecks.Any(v5 => v5.Mint == v3.Mint)
                      && db.TokenTrades.Any(t => t.Mint == v3.Mint))
            .OrderBy(v3 => v3.CheckedAtUtc)
            .Select(v3 => v3.Mint)
            .Distinct()
            .Take(BatchSize)
            .ToListAsync(ct);

        if (v3Candidates.Count == 0)
        {
            _logger.LogDebug("V5 scan: no candidates with trade activity in window");
            return;
        }

        _logger.LogInformation("V5 scan: {Count} candidates (V3≥{MinScore}, with trades)", v3Candidates.Count, _v5MinV3Score);

        int checkedCount = 0, withHits = 0;
        foreach (var mint in v3Candidates)
        {
            if (ct.IsCancellationRequested) break;

            try
            {
                var result = await checker.CheckAsync(mint, ct);
                var entity = new V5SmartMoneyCheckEntity
                {
                    Mint = result.Mint,
                    CheckedAtUtc = result.CheckedAtUtc,
                    KolBuysCount = result.KolBuysCount,
                    WhaleBuysCount = result.WhaleBuysCount,
                    SmartMoneyBuysCount = result.SmartMoneyBuysCount,
                    SniperBuysCount = result.SniperBuysCount,
                    DeveloperFlagsCount = result.DeveloperFlagsCount,
                    TotalSmartBuyers = result.TotalSmartBuyers,
                    Score = result.Score,
                    Signal = (int)result.Signal,
                    Notes = result.Notes,
                    DurationMs = result.DurationMs,
                    WeightedSmartScore = result.WeightedSmartScore
                };
                await repo.AddAsync(entity, ct);
                checkedCount++;
                if (result.TotalSmartBuyers > 0) withHits++;

                _logger.LogInformation("V5 score={Score} mint={Mint} smart={Total} (kol={K} whale={W} sm={S} sniper={Sn}) dev={D} dur={Dur}ms",
                    result.Score, mint, result.TotalSmartBuyers,
                    result.KolBuysCount, result.WhaleBuysCount, result.SmartMoneyBuysCount, result.SniperBuysCount,
                    result.DeveloperFlagsCount, result.DurationMs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "V5 check failed for {Mint}", mint);
            }
        }

        _logger.LogInformation("V5 tick done: {Checked} checks, {WithHits} with smart hits", checkedCount, withHits);
    }
}
