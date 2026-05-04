using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Worker pro V1 security checks. Spousti N paralelnich konzumentu z fronty.
/// Pro kazdy mint:
///   1. Settle delay (necha cas Solana RPC dohnat finality)
///   2. Volani Solana RPC (V1SecurityCheckService s built-in retry)
///   3. Persist do DB
/// </summary>
public sealed class V1SecurityCheckWorker : BackgroundService
{
    // 4 paralelni workery × 250ms throttle = ~16 req/s aggregate (public RPC ~10-20 r/s je OK).
    private const int ParallelWorkers = 4;
    // Throttle PER worker (ne globalni) — bezpecny default pro public RPC.
    private static readonly TimeSpan PerWorkerDelay = TimeSpan.FromMilliseconds(250);

    private readonly V1SecurityCheckQueue _queue;
    private readonly IV2DevWalletQueue _v2Queue;
    private readonly IV3HoldersQueue _v3Queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<V1SecurityCheckWorker> _logger;
    private readonly TimeSpan _settleDelay;

    public V1SecurityCheckWorker(
        V1SecurityCheckQueue queue,
        IV2DevWalletQueue v2Queue,
        IV3HoldersQueue v3Queue,
        IServiceScopeFactory scopeFactory,
        ILogger<V1SecurityCheckWorker> logger,
        IOptions<SolanaOptions> options)
    {
        _queue = queue;
        _v2Queue = v2Queue;
        _v3Queue = v3Queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
        // Public mainnet RPC ma lag 5-8s. Pro Helius lze snizit na 2s pres config.
        _settleDelay = TimeSpan.FromSeconds(Math.Max(0, options.Value.V1SettleDelaySeconds));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("V1SecurityCheckWorker starting with {N} parallel workers", ParallelWorkers);

        var workers = Enumerable.Range(0, ParallelWorkers)
            .Select(i => Task.Run(() => RunWorkerAsync(i, stoppingToken), stoppingToken))
            .ToArray();

        await Task.WhenAll(workers);

        _logger.LogInformation("V1SecurityCheckWorker stopping");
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
                _logger.LogError(ex, "V1 worker {Idx}: pipeline failed for {Mint}", workerIndex, req.Mint);
            }

            try { await Task.Delay(PerWorkerDelay, ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task ProcessAsync(V1CheckRequest req, CancellationToken ct)
    {
        try { await Task.Delay(_settleDelay, ct); }
        catch (OperationCanceledException) { return; }

        using var scope = _scopeFactory.CreateScope();
        var checker = scope.ServiceProvider.GetRequiredService<IV1SecurityCheckService>();
        var repo = scope.ServiceProvider.GetRequiredService<IV1SecurityCheckRepository>();

        var result = await checker.CheckAsync(req.Mint, req.BondingCurveKey, ct);

        var entity = new V1SecurityCheckEntity
        {
            Mint = result.Mint,
            BondingCurveKey = result.BondingCurveKey,
            CheckedAtUtc = result.CheckedAtUtc,
            MintAuthorityDisabled = result.MintAuthorityDisabled,
            FreezeAuthorityDisabled = result.FreezeAuthorityDisabled,
            BondingCurveOk = result.BondingCurveOk,
            PassedV1 = result.PassedV1,
            Notes = result.Notes,
            DurationMs = result.DurationMs,
            FailReasons = (int)result.FailReasons,
            IsToken2022 = result.IsToken2022
        };

        await repo.AddAsync(entity, ct);

        // Structured log: per-event V1 outcome (production debugging + analytics).
        if (result.PassedV1)
        {
            _logger.LogInformation("V1 PASS mint={Mint} dur={Dur}ms t2022={T22}",
                req.Mint, result.DurationMs, result.IsToken2022);
        }
        else
        {
            _logger.LogInformation("V1 FAIL mint={Mint} reasons={Reasons} dur={Dur}ms",
                req.Mint, (int)result.FailReasons, result.DurationMs);
        }

        // Phase 2+3 chain: pokud V1 PASS → enqueue V2 dev wallet check + V3 holders (paralelne).
        // FAIL preskocime — usetrime RPC volani pro tokeny ktere uz odmitneme.
        if (result.PassedV1)
        {
            if (!string.IsNullOrEmpty(req.DevWallet))
            {
                _v2Queue.Enqueue(new V2CheckRequest(req.Mint, req.DevWallet));
            }
            _v3Queue.Enqueue(new V3CheckRequest(req.Mint, req.DevWallet, req.BondingCurveKey));
        }
    }
}
