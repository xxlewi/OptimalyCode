using System.Collections.Concurrent;
using System.Threading.Channels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Worker pro V1 security checks. Konzumuje frontu mint adres, volá Solana RPC,
/// ukládá výsledky do DB. Rate-limit kvůli public RPC quotám.
/// </summary>
public sealed class V1SecurityCheckBackgroundService : BackgroundService, IV1SecurityCheckQueue
{
    private const int MaxQueue = 1000;
    // Konzervativně 4 req/s pro public Solana RPC (default ~10 req/s soft limit, 2 calls per check).
    private static readonly TimeSpan DelayBetweenChecks = TimeSpan.FromMilliseconds(500);
    // PumpPortal event prijde drive nez Solana RPC ma account confirmed → pockame na propagaci.
    // Public mainnet RPC (api.mainnet-beta) ma lag az ~5-8s. Pro lepsi pass rate prejit na Helius.
    private static readonly TimeSpan SettleDelay = TimeSpan.FromSeconds(8);

    private readonly Channel<V1CheckRequest> _channel = Channel.CreateBounded<V1CheckRequest>(
        new BoundedChannelOptions(MaxQueue)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

    // Deduplication — neprovádět check pro mint který už máme v této session.
    private readonly ConcurrentDictionary<string, byte> _seenMints = new();

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<V1SecurityCheckBackgroundService> _logger;
    private int _pendingCount;

    public V1SecurityCheckBackgroundService(
        IServiceScopeFactory scopeFactory,
        ILogger<V1SecurityCheckBackgroundService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public int PendingCount => Volatile.Read(ref _pendingCount);

    public void Enqueue(V1CheckRequest request)
    {
        if (string.IsNullOrEmpty(request.Mint)) return;
        if (!_seenMints.TryAdd(request.Mint, 0)) return; // už zařazeno/zkontrolováno

        if (_channel.Writer.TryWrite(request))
        {
            Interlocked.Increment(ref _pendingCount);
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("V1SecurityCheckBackgroundService started");

        await foreach (var req in _channel.Reader.ReadAllAsync(stoppingToken))
        {
            Interlocked.Decrement(ref _pendingCount);

            try
            {
                await ProcessAsync(req, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "V1 check pipeline failed for {Mint}", req.Mint);
            }

            try
            {
                await Task.Delay(DelayBetweenChecks, stoppingToken);
            }
            catch (OperationCanceledException) { break; }
        }

        _logger.LogInformation("V1SecurityCheckBackgroundService stopping");
    }

    private async Task ProcessAsync(V1CheckRequest req, CancellationToken ct)
    {
        // Pockame na on-chain propagaci, jinak hrozi race condition (account "neexistuje" zatim).
        try { await Task.Delay(SettleDelay, ct); }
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
            DurationMs = result.DurationMs
        };

        await repo.AddAsync(entity, ct);
    }
}
