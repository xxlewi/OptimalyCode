namespace OptimalyTrading.Infrastructure.Strategies;

/// <summary>
/// Konfigurace Smart Money Follow strategie (Phase 8.2). Bind v appsettings sekci "Strategies:SmartMoneyFollow".
/// </summary>
public sealed class SmartMoneyFollowOptions
{
    public const string SectionName = "Strategies:SmartMoneyFollow";

    /// <summary>Master switch. Default false — opt-in, ať se nestane že se začne BUY-ovat než ověříme behavior.</summary>
    public bool Enabled { get; set; } = false;

    /// <summary>Minimální PerformanceScore wallety (0-100), aby se počítala mezi "smart". Default 75 = top performers.</summary>
    public int MinPerformanceScore { get; set; } = 75;

    /// <summary>Min počet unique smart wallets co musí kupit stejný mint v okně, aby se emit-nul signál. Default 2.</summary>
    public int MinUniqueSmartBuyers { get; set; } = 2;

    /// <summary>Šířka detekčního okna v sekundách. Default 30s — typický pump.fun cluster co-buy.</summary>
    public int WindowSeconds { get; set; } = 30;

    /// <summary>Cooldown per mint po emitnutí signálu (sekundy) — abychom neflood-li bus opakovaně. Default 600s = 10min.</summary>
    public int CooldownSeconds { get; set; } = 600;

    /// <summary>Refresh smart wallet cache (sekundy). Default 300s = 5min — performance scores se nemění rychle.</summary>
    public int SmartWalletRefreshSeconds { get; set; } = 300;

    /// <summary>Max smart wallets v cache. Default 500 — top performers, žádný unbounded set.</summary>
    public int MaxSmartWalletsCached { get; set; } = 500;

    /// <summary>Confidence v emitovaných TokenSignal (0-100). Default 80 — silný signál, ale ne max.</summary>
    public int Confidence { get; set; } = 80;
}
