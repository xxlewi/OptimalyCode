using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Pre-loaduje AdaptiveSettings do cache při startu a refreshuje každých 60s.
/// Bez tohoto by GetCached vracel default i když AdaptiveSettings tabulka má hodnoty
/// (workers nikdy netriggerují async GetAsync, takže cache by zůstala prázdná).
/// </summary>
public sealed class AdaptiveSettingsCacheWarmer : BackgroundService
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(60);

    private readonly IAdaptiveSettingsService _settings;
    private readonly ILogger<AdaptiveSettingsCacheWarmer> _logger;

    public AdaptiveSettingsCacheWarmer(IAdaptiveSettingsService settings, ILogger<AdaptiveSettingsCacheWarmer> logger)
    {
        _settings = settings;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Initial pre-load. Důležité: před initial delay ostatních workerů aby viděli aktuální hodnoty.
        try
        {
            await _settings.RefreshCacheAsync(stoppingToken);
            _logger.LogInformation("AdaptiveSettings cache pre-loaded at startup");
        }
        catch (Exception ex) { _logger.LogError(ex, "AdaptiveSettings cache warmup failed at startup"); }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Task.Delay(RefreshInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }

            try { await _settings.RefreshCacheAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "AdaptiveSettings cache refresh failed"); }
        }
    }
}
