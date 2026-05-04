using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// V5 Smart Money worker — 2 paralelní konzumenti.
/// Lehčí query než V4 (jen DB lookup, žádný RPC) → 2 workers stačí.
/// </summary>
public sealed class V5SmartMoneyWorker : BackgroundService
{
    private const int ParallelWorkers = 2;
    private static readonly TimeSpan PerWorkerDelay = TimeSpan.FromMilliseconds(100);

    private readonly V5SmartMoneyQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<V5SmartMoneyWorker> _logger;

    public V5SmartMoneyWorker(
        V5SmartMoneyQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<V5SmartMoneyWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("V5SmartMoneyWorker starting with {N} parallel workers", ParallelWorkers);

        var workers = Enumerable.Range(0, ParallelWorkers)
            .Select(i => Task.Run(() => RunWorkerAsync(i, stoppingToken), stoppingToken))
            .ToArray();

        await Task.WhenAll(workers);
        _logger.LogInformation("V5SmartMoneyWorker stopping");
    }

    private async Task RunWorkerAsync(int workerIndex, CancellationToken ct)
    {
        await foreach (var req in _queue.Reader.ReadAllAsync(ct))
        {
            _queue.DecrementPending();

            try
            {
                await ProcessAsync(req.Mint, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "V5 worker {Idx}: pipeline failed for {Mint}", workerIndex, req.Mint);
            }

            try { await Task.Delay(PerWorkerDelay, ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task ProcessAsync(string mint, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var checker = scope.ServiceProvider.GetRequiredService<IV5SmartMoneyService>();
        var repo = scope.ServiceProvider.GetRequiredService<IV5SmartMoneyRepository>();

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
            DurationMs = result.DurationMs
        };

        await repo.AddAsync(entity, ct);

        _logger.LogInformation("V5 score={Score} mint={Mint} smart={Total} (kol={K} whale={W} sm={S} sniper={Sn}) dev={D} dur={Dur}ms",
            result.Score, mint, result.TotalSmartBuyers,
            result.KolBuysCount, result.WhaleBuysCount, result.SmartMoneyBuysCount, result.SniperBuysCount,
            result.DeveloperFlagsCount, result.DurationMs);
    }
}
