namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Snapshot stavu jedné narrative kategorie v daném čase.
/// NarrativeRotationDetector spočítá row per category každých 30 min (history time-series).
/// TokenProfileAggregator čte latest row per category pro aplikaci multiplieru.
///
/// Ne single global row — per-category umožňuje analytics (jak se vyvíjely AI tokeny v čase?).
/// </summary>
public sealed class NarrativeStateEntity
{
    public long Id { get; set; }

    /// <summary>Čas výpočtu snapshotu (UTC).</summary>
    public DateTime ComputedAtUtc { get; set; }

    /// <summary>Kategorie — int z NarrativeCategory enum.</summary>
    public int Category { get; set; }

    /// <summary>Sum BuySol5m za tokens v této kategorii za posledních 24h.</summary>
    public decimal Volume24hSol { get; set; }

    /// <summary>Sum BuySol5m za posledních 24-48h (referenční okno pro trend).</summary>
    public decimal VolumePrev24hSol { get; set; }

    /// <summary>(current - prev) / prev. 0 pokud prev = 0.</summary>
    public decimal TrendPct { get; set; }

    /// <summary>Počet unikátních mintů v kategorii za posledních 24h.</summary>
    public int TokenCount24h { get; set; }

    /// <summary>Počet V4 checks s OutcomeStatus1h = Pump v této kategorii za 24h (success rate proxy).</summary>
    public int PumpOutcomeCount24h { get; set; }

    /// <summary>Lifecycle stage — int z NarrativeLifecycle enum.</summary>
    public int Lifecycle { get; set; }

    /// <summary>True = aktuálně dominantní kategorie (top volume + positive trend).</summary>
    public bool IsDominant { get; set; }

    /// <summary>Multiplier 0.7-1.5 pro tokens v této kategorii.</summary>
    public decimal Multiplier { get; set; }
}
