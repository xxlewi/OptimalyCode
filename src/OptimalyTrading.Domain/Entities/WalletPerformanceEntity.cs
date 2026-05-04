namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Per-wallet aggregated performance metrics — recomputed periodically by WalletPerformanceTracker.
/// Slouží jako richer foundation pro SmartMoney classification (binary win/loss → multi-metric profile).
///
/// Účel:
///  - Lepší klasifikace v WalletNetworkBuilder (ne jen "kupil pump", ale "kupil pump + diamond hands + organic timing")
///  - Phase 7 buy decision využívá per-wallet edge case detection
///  - Forensic analysis (kdo profituje z které pump fáze)
///
/// Recomputed every 30 min z token_trades + v4_velocity_checks (outcomes).
/// </summary>
public sealed class WalletPerformanceEntity
{
    public long Id { get; set; }

    /// <summary>Wallet address (Solana base58).</summary>
    public string Address { get; set; } = "";

    public DateTime LastComputedAtUtc { get; set; }

    // === Trade aggregates ===

    /// <summary>Total buy txs ever observed v naší DB.</summary>
    public int BuyTxCount { get; set; }

    /// <summary>Total sell txs ever observed.</summary>
    public int SellTxCount { get; set; }

    /// <summary>Distinct tokens (mints) co kupil.</summary>
    public int DistinctTokensBought { get; set; }

    /// <summary>Total SOL spent na buys (gross).</summary>
    public decimal TotalBuySolVolume { get; set; }

    /// <summary>Total SOL received ze sells (gross).</summary>
    public decimal TotalSellSolVolume { get; set; }

    /// <summary>
    /// Estimated realized PnL = TotalSellSolVolume - TotalBuySolVolume.
    /// POZOR: ignoruje aktuálně držené tokeny (paper PnL). Pro realized only.
    /// </summary>
    public decimal EstimatedRealizedPnLSol { get; set; }

    // === Win rate metrics ===

    /// <summary>Počet buys tokenů co měly V4 outcome = Pump (≥30% MC growth).</summary>
    public int WinningBuysCount { get; set; }

    /// <summary>Počet buys tokenů co měly V4 outcome = Dump (≤-30%).</summary>
    public int LosingBuysCount { get; set; }

    /// <summary>Počet buys tokenů co měly V4 outcome = Neutral (-30%..+30%).</summary>
    public int NeutralBuysCount { get; set; }

    /// <summary>Win rate = WinningBuysCount / (WinningBuysCount + LosingBuysCount + NeutralBuysCount).</summary>
    public decimal WinRate { get; set; }

    // === Behavioral patterns ===

    /// <summary>Avg hold duration (minutes) — buy → sell time pro tokens kde má oboje.</summary>
    public decimal AvgHoldMinutes { get; set; }

    /// <summary>% buys při BC > 70% (fresh phase) — risky early buyer pattern.</summary>
    public decimal FreshBcBuyPct { get; set; }

    /// <summary>% buys při BC < 50% (mature phase) — patient buyer pattern.</summary>
    public decimal MatureBuyPct { get; set; }

    /// <summary>Median UTC hour kdy obchoduje (0-23). Bot detection — vždy stejná hodina = automated.</summary>
    public int MedianUtcHour { get; set; }

    /// <summary>Standard deviation activity hours — nízká = bot, vysoká = human/various sessions.</summary>
    public decimal HourSpread { get; set; }

    /// <summary>Počet "burst windows" — okna 1h kdy kupil 5+ tokenů (bot pattern).</summary>
    public int BurstWindowsCount { get; set; }

    // === Composite score ===

    /// <summary>Composite performance score 0-100 (higher = better trader).</summary>
    public int PerformanceScore { get; set; }
}
