using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;

namespace OptimalyTrading.Infrastructure.Strategies;

/// <summary>
/// Phase 8.1 foundation. Single-consumer worker — přečte signály z <see cref="ITokenSignalBus"/>
/// a převede je na BUY přes <see cref="IExecutionService.BuyFromSignalAsync"/>.
///
/// Buy size se čte z AdaptiveSettingKeys.DefaultBuySol (stejný klíč jako legacy ExecutionWorker
/// — sjednocená kalibrace přes Market Regime). Idempotence (1 pozice per mint) řeší IExecutionService.
/// </summary>
public sealed class StrategySignalConsumerWorker : BackgroundService
{
    private const decimal DefaultBuySolFallback = 0.05m;

    private readonly ITokenSignalBus _bus;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IAdaptiveSettingsService _settings;
    private readonly ILogger<StrategySignalConsumerWorker> _logger;

    public StrategySignalConsumerWorker(
        ITokenSignalBus bus,
        IServiceScopeFactory scopeFactory,
        IAdaptiveSettingsService settings,
        ILogger<StrategySignalConsumerWorker> logger)
    {
        _bus = bus;
        _scopeFactory = scopeFactory;
        _settings = settings;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("StrategySignalConsumerWorker starting");

        // Phase 8.7 fix #8: pre-warm DefaultBuySol — zabrání použít fallback při prvních signálech.
        try { await _settings.GetAsync(AdaptiveSettingKeys.DefaultBuySol, DefaultBuySolFallback, stoppingToken); }
        catch (Exception ex) { _logger.LogWarning(ex, "Adaptive cache pre-warm failed"); }

        try
        {
            await foreach (var signal in _bus.ReadAllAsync(stoppingToken))
            {
                if (stoppingToken.IsCancellationRequested) break;
                try
                {
                    await ProcessSignalAsync(signal, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Signal processing failed: mint={Mint} strategy={Strategy}",
                        signal.Mint, signal.StrategyName);
                }
            }
        }
        catch (OperationCanceledException) { /* shutdown */ }

        _logger.LogInformation("StrategySignalConsumerWorker stopped");
    }

    private async Task ProcessSignalAsync(Application.Models.TokenSignal signal, CancellationToken ct)
    {
        var buySol = _settings.GetCached(AdaptiveSettingKeys.DefaultBuySol, DefaultBuySolFallback);

        using var scope = _scopeFactory.CreateScope();
        var executor = scope.ServiceProvider.GetRequiredService<IExecutionService>();

        var pos = await executor.BuyFromSignalAsync(signal, buySol, ct);
        if (pos == null)
        {
            _logger.LogDebug("Signal {Strategy}/{Mint} declined (no position created)",
                signal.StrategyName, signal.Mint);
        }
    }
}
