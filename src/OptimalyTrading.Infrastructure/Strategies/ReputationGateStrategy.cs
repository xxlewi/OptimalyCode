using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;

namespace OptimalyTrading.Infrastructure.Strategies;

/// <summary>
/// Phase 8.3 Reputation Gate. Když dev wallet s past pump history (≥3 mints, ≥1 pump, avg peak ≥2×)
/// vytvoří nový token přes pump.fun, emit <see cref="TokenSignal"/> s confidence 85.
///
/// Pattern: trusted creator launchne nový mint → high probability pump (proven track record).
/// Per-mint cooldown 0 — každý nový mint je samostatná příležitost.
///
/// Cache se refreshuje každých 5min přes <see cref="IPumpPortalEventRepository.GetTrustedDevWalletsAsync"/>.
/// </summary>
public sealed class ReputationGateStrategy : BackgroundService, IStrategy
{
    public string Name => "reputation-gate";
    public string Description => "Trusted creator (3+ past tokens, 1+ pump, avg ≥2× peak) launchne nový token → BUY.";
    public bool Enabled => _options.Enabled;

    private readonly IPumpPortalClient _pumpPortal;
    private readonly ITokenSignalBus _bus;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ReputationGateOptions _options;
    private readonly ILogger<ReputationGateStrategy> _logger;

    private volatile IReadOnlyDictionary<string, TrustedDevStats> _trustedDevs =
        new Dictionary<string, TrustedDevStats>();
    private DateTime _trustedDevsLoadedAtUtc = DateTime.MinValue;

    private readonly ConcurrentDictionary<string, DateTime> _publishedAtUtc = new();

    public ReputationGateStrategy(
        IPumpPortalClient pumpPortal,
        ITokenSignalBus bus,
        IServiceScopeFactory scopeFactory,
        IOptions<ReputationGateOptions> options,
        ILogger<ReputationGateStrategy> logger)
    {
        _pumpPortal = pumpPortal;
        _bus = bus;
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("ReputationGateStrategy disabled (Strategies:ReputationGate:Enabled=false), skip");
            return;
        }

        _logger.LogInformation(
            "ReputationGateStrategy starting — minTokens={Tokens}, minPumps={Pumps}, minAvgPeak={Peak}×",
            _options.MinPastTokens, _options.MinPumpCount, _options.MinAvgPeakMultiplier);

        await RefreshTrustedDevsAsync(stoppingToken);

        try
        {
            await foreach (var ev in _pumpPortal.SubscribeCreateEventsAsync(stoppingToken))
            {
                if (stoppingToken.IsCancellationRequested) break;

                if (ShouldRefreshCache())
                {
                    await RefreshTrustedDevsAsync(stoppingToken);
                }

                try
                {
                    await ProcessCreateEventAsync(ev, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "ReputationGate processing failed: mint={Mint} dev={Dev}",
                        ev.Mint, ev.TraderPublicKey);
                }
            }
        }
        catch (OperationCanceledException) { /* shutdown */ }

        _logger.LogInformation("ReputationGateStrategy stopped");
    }

    private async Task ProcessCreateEventAsync(Domain.Entities.PumpPortalCreateEventEntity ev, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(ev.TraderPublicKey) || string.IsNullOrEmpty(ev.Mint)) return;

        if (!_trustedDevs.TryGetValue(ev.TraderPublicKey, out var stats)) return;

        // Cooldown — pokud jsme pro tento mint už publish-li (race protection při WS reconnect replay).
        if (_options.CooldownSeconds > 0 && _publishedAtUtc.TryGetValue(ev.Mint, out var lastPub))
        {
            if ((DateTime.UtcNow - lastPub).TotalSeconds < _options.CooldownSeconds) return;
        }

        if (!_publishedAtUtc.TryAdd(ev.Mint, DateTime.UtcNow)) return; // double-emit guard

        var reason = $"reputation-gate: dev {Truncate(ev.TraderPublicKey)} " +
                     $"({stats.PastTokensCount} past, {stats.PumpCount} pumps, avg {stats.AvgPeakMultiplier:0.00}× peak)";

        var signal = new TokenSignal
        {
            Mint = ev.Mint,
            Symbol = ev.Symbol,
            StrategyName = Name,
            Confidence = _options.Confidence,
            DetectedAtUtc = ev.ReceivedAtUtc,
            DecisionAtUtc = DateTime.UtcNow,
            MarketCapSolAtSignal = ev.MarketCapSol,
            Reason = reason
        };

        await _bus.PublishAsync(signal, ct);
        _logger.LogInformation(
            "ReputationGate signal — mint={Mint} dev={Dev} pastTokens={Past} pumps={Pumps} avgPeak={Peak:0.00}× conf={Conf}",
            ev.Mint, Truncate(ev.TraderPublicKey), stats.PastTokensCount, stats.PumpCount, stats.AvgPeakMultiplier, _options.Confidence);
    }

    private bool ShouldRefreshCache() =>
        (DateTime.UtcNow - _trustedDevsLoadedAtUtc).TotalSeconds >= _options.CacheRefreshSeconds;

    private async Task RefreshTrustedDevsAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<IPumpPortalEventRepository>();
            var fresh = await repo.GetTrustedDevWalletsAsync(
                _options.MinPastTokens,
                _options.MinPumpCount,
                _options.MinAvgPeakMultiplier,
                ct);

            _trustedDevs = fresh;
            _trustedDevsLoadedAtUtc = DateTime.UtcNow;
            _logger.LogInformation(
                "ReputationGate cache refreshed: {Count} trusted devs (≥{Tokens} mints, ≥{Pumps} pumps, ≥{Peak:0.00}× avg)",
                fresh.Count, _options.MinPastTokens, _options.MinPumpCount, _options.MinAvgPeakMultiplier);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ReputationGate cache refresh failed (keeping previous {Count})", _trustedDevs.Count);
        }
    }

    private static string Truncate(string addr) =>
        addr.Length <= 8 ? addr : $"{addr[..4]}…{addr[^4..]}";
}
