namespace OptimalyTrading.Infrastructure.Strategies;

/// <summary>
/// Konfigurace Reputation Gate strategie (Phase 8.3). Bind v "Strategies:ReputationGate".
/// </summary>
public sealed class ReputationGateOptions
{
    public const string SectionName = "Strategies:ReputationGate";

    /// <summary>Master switch. Default false — opt-in.</summary>
    public bool Enabled { get; set; } = false;

    /// <summary>Min počet past tokens dev walletu (unique mints). Default 3 = 3+ pumps history.</summary>
    public int MinPastTokens { get; set; } = 3;

    /// <summary>Min počet past tokens co měly Pump outcome. Default 1 — alespoň 1× se mu povedl pump.</summary>
    public int MinPumpCount { get; set; } = 1;

    /// <summary>Min průměrný peak multiplier napříč history. Default 2.0× = average performance ≥ 2×.</summary>
    public decimal MinAvgPeakMultiplier { get; set; } = 2.0m;

    /// <summary>Cooldown per (dev, mint) v sekundách. Default 0 — každý nový mint trusted devu je signál.</summary>
    public int CooldownSeconds { get; set; } = 0;

    /// <summary>Refresh cache (sekundy). Default 300s = 5min.</summary>
    public int CacheRefreshSeconds { get; set; } = 300;

    /// <summary>Confidence v emit-ovaných TokenSignal (0-100). Default 85 — silnější než smart-follow (vyšší konvikt).</summary>
    public int Confidence { get; set; } = 85;
}
