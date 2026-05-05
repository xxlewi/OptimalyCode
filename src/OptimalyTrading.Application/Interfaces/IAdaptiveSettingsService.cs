using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Adaptive settings — central place pro tunitelné prahy které mohou být přepsány
/// AdaptiveCalibrator workerem (auto), manuálně přes UI, nebo zůstanou na hardcoded defaultu.
///
/// Konzumenti (workers) volají <see cref="GetAsync"/> s vlastním fallbackem na hardcoded default.
/// Cache: 60s TTL (memory) — lehké round-trip vs. throughput.
/// </summary>
public interface IAdaptiveSettingsService
{
    /// <summary>Získej hodnotu — adaptive override pokud existuje, jinak fallback default.</summary>
    Task<decimal> GetAsync(string key, decimal defaultValue, CancellationToken ct = default);

    /// <summary>Synchronní varianta s cache hit (typicky &lt;1µs). Pro hot path v workers.</summary>
    decimal GetCached(string key, decimal defaultValue);

    /// <summary>Set value (auto / manual). Audituje do history.</summary>
    Task SetAsync(
        string key, decimal value, string source,
        string? rationale = null,
        long? regimeSnapshotId = null,
        int? sampleSize = null,
        int? rollingWindowHours = null,
        DateTime? expiresAtUtc = null,
        CancellationToken ct = default);

    /// <summary>Wipe manual override → fallback na auto/default.</summary>
    Task ClearAsync(string key, CancellationToken ct = default);

    /// <summary>Snapshot všech aktuálních settingů.</summary>
    Task<IReadOnlyList<AdaptiveSettingEntity>> GetAllAsync(CancellationToken ct = default);

    /// <summary>History entries pro klíč (newest first).</summary>
    Task<IReadOnlyList<AdaptiveSettingHistoryEntity>> GetHistoryAsync(string key, int limit = 50, CancellationToken ct = default);

    /// <summary>Refresh celé in-memory cache z DB. Volá AdaptiveSettingsCacheWarmer
    /// při startu + periodicky každých 60s, aby <see cref="GetCached"/> nikdy
    /// nevracel default kvůli cache miss.</summary>
    Task RefreshCacheAsync(CancellationToken ct = default);
}

/// <summary>Centralizovaný registr klíčů — type-safe konstanty místo magic stringů.</summary>
public static class AdaptiveSettingKeys
{
    // === V4 backtest validation ===
    public const string PumpThresholdPct = "v4-pump-threshold-pct";
    public const string DumpThresholdPct = "v4-dump-threshold-pct";
    public const string ValidationDelayMin = "v4-validation-delay-min";
    public const string WindowStartOffsetMin = "v4-window-start-offset-min";
    public const string WindowEndOffsetMin = "v4-window-end-offset-min";

    // === Trading TP/SL ladder ===
    public const string Tp1Multi = "tp1-multi";
    public const string Tp2Multi = "tp2-multi";
    public const string Tp3Multi = "tp3-multi";
    public const string SlMulti = "sl-multi";

    // === Time-based exit ===
    public const string MaxHoldHours = "max-hold-hours";
    public const string TimeExitMinPeak = "time-exit-min-peak";

    // === Decision pipeline ===
    public const string MinFinalScoreForAutoBuy = "min-final-score-auto-buy";
    public const string MinFinalScoreForBackfill = "min-final-score-backfill";
    public const string DefaultBuySol = "default-buy-sol";

    // === Trailing stop ===
    /// <summary>Min peak multiplier kdy se aktivuje trailing stop. Default 1.5×.</summary>
    public const string TrailActivationMulti = "trail-activation-multi";
    /// <summary>Drawdown od peaku kdy trailing stop fíruje exit. 0.7 = exit když current ≤ 70% peaku.</summary>
    public const string TrailDrawdownMulti = "trail-drawdown-multi";

    // === Cluster detection ===
    public const string ClusterSuperHubDegree = "cluster-super-hub-degree";
}
