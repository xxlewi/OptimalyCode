namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// V5 Smart Money check snapshot — kolik známých smart wallets koupilo daný token.
/// Worker spustí po V3 PASS (≥7) — analogicky k V4 chain.
/// </summary>
public sealed class V5SmartMoneyCheckEntity
{
    public long Id { get; set; }

    public string Mint { get; set; } = "";

    public DateTime CheckedAtUtc { get; set; }

    /// <summary>Počet KOL walletů co koupili.</summary>
    public int KolBuysCount { get; set; }

    /// <summary>Počet Whale walletů co koupili.</summary>
    public int WhaleBuysCount { get; set; }

    /// <summary>Počet SmartMoney walletů co koupili.</summary>
    public int SmartMoneyBuysCount { get; set; }

    /// <summary>Počet Sniper walletů co koupili.</summary>
    public int SniperBuysCount { get; set; }

    /// <summary>Počet Developer walletů detekovaných (negativní signal).</summary>
    public int DeveloperFlagsCount { get; set; }

    /// <summary>Total unique smart wallets co koupili (sum bez Developer).</summary>
    public int TotalSmartBuyers { get; set; }

    /// <summary>V5 Velocity score 0-10. Vyšší = víc smart confirmation.</summary>
    public int Score { get; set; }

    /// <summary>Bitmaska V5Signal flagů.</summary>
    public int Signal { get; set; }

    public string? Notes { get; set; }

    public int DurationMs { get; set; }

    /// <summary>Avg PerformanceScore (0-100) napříč smart buyery — Phase A weighting.
    /// 0 = žádné perf data nebo žádné smart buyers. 50+ = HighPerfCluster bonus, 75+ = Elite.</summary>
    public int WeightedSmartScore { get; set; }
}
