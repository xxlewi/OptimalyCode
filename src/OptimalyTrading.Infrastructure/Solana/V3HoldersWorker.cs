using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// V3 holders worker — 4 paralelni konzumenti z fronty.
/// Settle delay 5s — holders se aktualizují rychleji než dev wallet stats,
/// ale RPC stejně potřebuje propagaci po fresh tokenu.
/// </summary>
public sealed class V3HoldersWorker : BackgroundService
{
    private const int ParallelWorkers = 4;
    private static readonly TimeSpan PerWorkerDelay = TimeSpan.FromMilliseconds(250);

    private readonly V3HoldersQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<V3HoldersWorker> _logger;
    private readonly TimeSpan _settleDelay;
    private readonly bool _v4Enabled;
    private readonly int _v4MinV3Score;
    private readonly IV4SubscriptionManager _v4SubscriptionManager;
    private readonly bool _v5Enabled;
    private readonly int _v5MinV3Score;
    private readonly IV5SmartMoneyQueue _v5Queue;

    public V3HoldersWorker(
        V3HoldersQueue queue,
        IServiceScopeFactory scopeFactory,
        ILogger<V3HoldersWorker> logger,
        IOptions<SolanaOptions> options,
        IV4SubscriptionManager v4SubscriptionManager,
        IV5SmartMoneyQueue v5Queue)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _settleDelay = TimeSpan.FromSeconds(Math.Max(0, options.Value.V3SettleDelaySeconds));
        _v4Enabled = options.Value.V4Enabled;
        _v4MinV3Score = options.Value.V4MinV3Score;
        _v4SubscriptionManager = v4SubscriptionManager;
        _v5Enabled = options.Value.V5Enabled;
        _v5MinV3Score = options.Value.V5MinV3Score;
        _v5Queue = v5Queue;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("V3HoldersWorker starting with {N} parallel workers", ParallelWorkers);

        var workers = Enumerable.Range(0, ParallelWorkers)
            .Select(i => Task.Run(() => RunWorkerAsync(i, stoppingToken), stoppingToken))
            .ToArray();

        await Task.WhenAll(workers);
        _logger.LogInformation("V3HoldersWorker stopping");
    }

    private async Task RunWorkerAsync(int workerIndex, CancellationToken ct)
    {
        await foreach (var req in _queue.Reader.ReadAllAsync(ct))
        {
            _queue.DecrementPending();

            try
            {
                await ProcessAsync(req, ct);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "V3 worker {Idx}: pipeline failed for {Mint}", workerIndex, req.Mint);
            }

            try { await Task.Delay(PerWorkerDelay, ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task ProcessAsync(V3CheckRequest req, CancellationToken ct)
    {
        try { await Task.Delay(_settleDelay, ct); }
        catch (OperationCanceledException) { return; }

        using var scope = _scopeFactory.CreateScope();
        var checker = scope.ServiceProvider.GetRequiredService<IV3HoldersService>();
        var repo = scope.ServiceProvider.GetRequiredService<IV3HoldersRepository>();

        var result = await checker.CheckAsync(req.Mint, req.DevWallet, req.BondingCurveKey, ct);

        var entity = new V3HoldersCheckEntity
        {
            Mint = result.Mint,
            DevWallet = result.DevWallet,
            CheckedAtUtc = result.CheckedAtUtc,
            Top10ConcentrationPct = result.Top10ConcentrationPct,
            DevHoldingPct = result.DevHoldingPct,
            BondingCurvePct = result.BondingCurvePct,
            TopHolderPct = result.TopHolderPct,
            HoldersTopN = result.HoldersTopN,
            Score = result.Score,
            FailReasons = (int)result.FailReasons,
            Notes = result.Notes,
            DurationMs = result.DurationMs
        };

        await repo.AddAsync(entity, ct);

        _logger.LogInformation("V3 score={Score} mint={Mint} top10={T:0.0}% dev={D:0.0}% bc={B:0.0}% whale={W:0.0}% holders={N} reasons={R} dur={Dur}ms",
            result.Score, req.Mint,
            result.Top10ConcentrationPct, result.DevHoldingPct, result.BondingCurvePct, result.TopHolderPct,
            result.HoldersTopN, (int)result.FailReasons, result.DurationMs);

        // V3 → V4 chain: high quality tokens (score ≥ V4MinV3Score) → start velocity tracking.
        if (_v4Enabled && result.Score >= _v4MinV3Score)
        {
            try
            {
                await _v4SubscriptionManager.SubscribeAsync(req.Mint, ct);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "V4 subscribe failed for mint {Mint}", req.Mint);
            }
        }

        // V3 → V5 chain: tokeny s V3 ≥ V5MinV3Score → smart money check.
        if (_v5Enabled && result.Score >= _v5MinV3Score)
        {
            _v5Queue.Enqueue(new Application.Models.V5CheckRequest(req.Mint));
        }

        // Retry po RPC failure
        var rpcFailed = result.FailReasons.HasFlag(V3FailReason.HoldersRpcUnavailable)
            || result.FailReasons.HasFlag(V3FailReason.SupplyRpcUnavailable);
        if (rpcFailed)
        {
            _queue.Forget(req.Mint);
        }
    }
}
