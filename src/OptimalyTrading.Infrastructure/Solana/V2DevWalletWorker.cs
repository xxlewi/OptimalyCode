using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Worker pro V2 dev wallet checks. 4 paralelni konzumenti z fronty.
/// V2 nepotrebuje settle delay (wallet existuje davno) — primy RPC.
/// Cache hit znamena casto ~0ms RPC time.
/// </summary>
public sealed class V2DevWalletWorker : BackgroundService
{
    private const int ParallelWorkers = 4;
    // 4 × 250ms = ~16 r/s aggregate. Public Solana RPC tolerance ~10-20 r/s — bezpecna hranice.
    private static readonly TimeSpan PerWorkerDelay = TimeSpan.FromMilliseconds(250);

    private readonly V2DevWalletQueue _queue;
    private readonly IV3HoldersQueue _v3Queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<V2DevWalletWorker> _logger;
    private readonly int _v3MinScore;
    private readonly double _v3SamplingRate;
    private readonly Random _sampleRng = new();

    public V2DevWalletWorker(
        V2DevWalletQueue queue,
        IV3HoldersQueue v3Queue,
        IServiceScopeFactory scopeFactory,
        ILogger<V2DevWalletWorker> logger,
        IOptions<SolanaOptions> options)
    {
        _queue = queue;
        _v3Queue = v3Queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _v3MinScore = options.Value.V3MinV2Score;
        _v3SamplingRate = Math.Clamp(options.Value.V3SamplingRate, 0.0, 1.0);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("V2DevWalletWorker starting with {N} parallel workers", ParallelWorkers);

        var workers = Enumerable.Range(0, ParallelWorkers)
            .Select(i => Task.Run(() => RunWorkerAsync(i, stoppingToken), stoppingToken))
            .ToArray();

        await Task.WhenAll(workers);

        _logger.LogInformation("V2DevWalletWorker stopping");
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
                _logger.LogError(ex, "V2 worker {Idx}: pipeline failed for {Mint}", workerIndex, req.Mint);
            }

            try { await Task.Delay(PerWorkerDelay, ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task ProcessAsync(V2CheckRequest req, CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var checker = scope.ServiceProvider.GetRequiredService<IV2DevWalletService>();
        var repo = scope.ServiceProvider.GetRequiredService<IV2DevWalletRepository>();

        var result = await checker.CheckAsync(req.Mint, req.DevWallet, ct);

        var entity = new V2DevWalletCheckEntity
        {
            Mint = result.Mint,
            DevWallet = result.DevWallet,
            CheckedAtUtc = result.CheckedAtUtc,
            TotalTokensCount = result.TotalTokensCount,
            RecentTokensCount = result.RecentTokensCount,
            WalletAgeDays = result.WalletAgeDays,
            SolBalance = result.SolBalance,
            Score = result.Score,
            FailReasons = (int)result.FailReasons,
            Notes = result.Notes,
            DurationMs = result.DurationMs,
            DevAvgPeakMultiplier = result.DevAvgPeakMultiplier,
            DevPastPumpCount = result.DevPastPumpCount,
            DevPastTokensCount = result.DevPastTokensCount
        };

        await repo.AddAsync(entity, ct);

        // Structured log per-event V2 outcome.
        _logger.LogInformation("V2 score={Score} mint={Mint} dev={Dev} lifetime={Tx} burst24h={B} ageDays={Age} sol={Sol:0.000} reasons={R} dur={Dur}ms",
            result.Score, req.Mint, req.DevWallet,
            result.TotalTokensCount, result.RecentTokensCount, result.WalletAgeDays,
            result.SolBalance, (int)result.FailReasons, result.DurationMs);

        // Pokud RPC byl unavailable, povolime retry — jinak zustal by token v dedup setu navzdy
        // a nikdy bychom nezachytili realna data po RPC obnove.
        var rpcFailed = result.FailReasons.HasFlag(Domain.Enums.V2FailReason.SignaturesRpcUnavailable)
            || result.FailReasons.HasFlag(Domain.Enums.V2FailReason.BalanceRpcUnavailable);
        if (rpcFailed)
        {
            _queue.Forget(req.Mint, req.DevWallet);
        }

        // Phase 3 chain: V2 score >= threshold AND sampling pass → enqueue V3 holders.
        // Sampling sniži V3 RPC zatez (Helius free tier ma 1M req/měsíc) — pro full
        // production nastavit V3SamplingRate=1.0 nebo placena tier.
        if (!rpcFailed && result.Score >= _v3MinScore && _sampleRng.NextDouble() < _v3SamplingRate)
        {
            _v3Queue.Enqueue(new V3CheckRequest(req.Mint, req.DevWallet, req.BondingCurveKey));
        }
    }
}
