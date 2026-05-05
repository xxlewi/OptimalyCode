namespace OptimalyTrading.Infrastructure.Strategies;

/// <summary>
/// Konfigurace Cluster Sniper strategie (Phase 8.4). Bind v "Strategies:ClusterSniper".
/// </summary>
public sealed class ClusterSniperOptions
{
    public const string SectionName = "Strategies:ClusterSniper";

    /// <summary>Master switch. Default false — opt-in.</summary>
    public bool Enabled { get; set; } = false;

    /// <summary>Min SharedTokensCount edge thresholdu — wallet je "v clusteru" když má alespoň 1 edge se ≥X shared tokeny. Default 3.</summary>
    public int MinSharedTokens { get; set; } = 3;

    /// <summary>Min počet unique cluster wallets co kupí stejný mint v okně. Default 3.</summary>
    public int MinUniqueClusterBuyers { get; set; } = 3;

    /// <summary>Šířka detekčního okna (sekundy). Default 10s — užší než smart-follow (30s) protože cluster je tightly coordinated.</summary>
    public int WindowSeconds { get; set; } = 10;

    /// <summary>Cooldown per mint (sekundy). Default 600 = 10min.</summary>
    public int CooldownSeconds { get; set; } = 600;

    /// <summary>Refresh cache (sekundy). Default 300s = 5min.</summary>
    public int CacheRefreshSeconds { get; set; } = 300;

    /// <summary>Confidence v emit-ovaných TokenSignal. Default 78 — pod smart-follow (80) protože cluster může být wash-trading ring.</summary>
    public int Confidence { get; set; } = 78;
}
