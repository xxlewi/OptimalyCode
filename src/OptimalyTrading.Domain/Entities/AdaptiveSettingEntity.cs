namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Adaptivní setting — současná hodnota threshold/parametru, který může být přepsán
/// AdaptiveCalibrator workerem (auto), manuálně přes UI, nebo zůstane jako default.
///
/// Workers (ExecutionWorker, V4BacktestWorker, ...) ho čtou přes IAdaptiveSettingsService
/// s fallbackem na hardcoded default. Každá změna je auditována v AdaptiveSettingHistory.
/// </summary>
public sealed class AdaptiveSettingEntity
{
    /// <summary>Klíč (kebab-case): "pump-threshold-pct", "tp1-multi", "decision-auto-buy", ...</summary>
    public string Key { get; set; } = "";

    /// <summary>Aktuální hodnota (decimal pro flexibility — int hodnoty stejně sedí).</summary>
    public decimal Value { get; set; }

    /// <summary>Zdroj: "default", "auto" (calibrator), "manual" (user override).</summary>
    public string Source { get; set; } = "default";

    /// <summary>Kdy byla hodnota nastavena.</summary>
    public DateTime ComputedAtUtc { get; set; }

    /// <summary>Velikost vzorku použitého pro výpočet (pro confidence). Null pro manual/default.</summary>
    public int? SampleSize { get; set; }

    /// <summary>Rolling window v hodinách použitý pro výpočet (1/6/24/168). Null pro manual/default.</summary>
    public int? RollingWindowHours { get; set; }

    /// <summary>Rationale text — proč tato hodnota.</summary>
    public string? Notes { get; set; }

    /// <summary>Manuální override expiruje v tento čas → fallback na auto. Null = nikdy.</summary>
    public DateTime? ExpiresAtUtc { get; set; }
}

/// <summary>
/// Audit log změn AdaptiveSetting. Každá set operace zapíše history record.
/// Slouží pro debugging ("proč se prahy změnily v 14:00?") + UI graph.
/// </summary>
public sealed class AdaptiveSettingHistoryEntity
{
    public long Id { get; set; }

    public string Key { get; set; } = "";

    public decimal? OldValue { get; set; }

    public decimal NewValue { get; set; }

    public string Source { get; set; } = "default";

    public DateTime ChangedAtUtc { get; set; }

    /// <summary>Reference na regime snapshot pokud změna byla auto-driven.</summary>
    public long? MarketRegimeSnapshotId { get; set; }

    public string? Rationale { get; set; }
}
