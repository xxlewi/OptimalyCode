namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Master per-token aggregát všech detection signálů.
/// Recomputed periodicky TokenProfileAggregator workerem (5 min).
///
/// Účel:
///  - 1 entity per token = single source of truth (žádné JOINs across V1-V5 tables)
///  - Pre-computed FinalScore pro fast Phase 7 buy decision queries
///  - UI master dashboard (ne 5 separátních phase grids)
/// </summary>
public sealed class TokenProfileEntity
{
    public long Id { get; set; }

    public string Mint { get; set; } = "";

    public string DevWallet { get; set; } = "";

    public string Symbol { get; set; } = "";

    public string Name { get; set; } = "";

    public DateTime FirstSeenAtUtc { get; set; }

    public DateTime LastUpdatedAtUtc { get; set; }

    // === V1 Security ===
    public bool PassedV1 { get; set; }
    public int V1FailReasons { get; set; }
    public bool IsToken2022 { get; set; }

    // === V2 Dev Wallet ===
    public int V2Score { get; set; }
    public int V2FailReasons { get; set; }

    // === V3 Holders ===
    public int V3Score { get; set; }
    public int V3FailReasons { get; set; }
    public decimal Top10ConcentrationPct { get; set; }
    public decimal DevHoldingPct { get; set; }
    public decimal BondingCurvePct { get; set; }
    public int V3SmartHolders { get; set; }
    public int V3SniperHolders { get; set; }
    public int V3DeveloperSubWallets { get; set; }

    // === V4 Velocity (latest) ===
    public int V4Score { get; set; }
    public int V4Signal { get; set; }
    public int V4TradeCount5m { get; set; }
    public decimal V4BuySellRatio { get; set; }
    public decimal V4MarketCapSol { get; set; }
    public int V4SmartBuyers { get; set; }
    public int V4SniperBuyers { get; set; }
    public int V4DeveloperBuyers { get; set; }
    /// <summary>V4 Pump count — kolik V4 checků pro tento mint mělo OutcomeStatus1h = Pump.</summary>
    public int V4PumpOutcomes { get; set; }
    /// <summary>V4 Dump count.</summary>
    public int V4DumpOutcomes { get; set; }

    // === V5 Smart Money (latest) ===
    public int V5Score { get; set; }
    public int V5TotalSmartBuyers { get; set; }

    // === V6 Social (Phase 6) ===
    public int V6Score { get; set; }
    public int V6Signal { get; set; }
    public bool V6HasTwitter { get; set; }
    public bool V6HasTelegram { get; set; }
    public bool V6HasWebsite { get; set; }
    public decimal? V6Volume24hUsd { get; set; }

    // === Network signals ===
    /// <summary>Kolik wallets z meaningful clusters (≥3 shared tokens) koupilo tento token.</summary>
    public int ClusterMembersBought { get; set; }

    /// <summary>Kolik tokens je similar (jaccard ≥ 0.05) k tomuto.</summary>
    public int SimilarTokensCount { get; set; }

    /// <summary>Kolik z těch similar tokens mělo Pump outcome (follow-the-money signal).</summary>
    public int SimilarPumpedTokensCount { get; set; }

    /// <summary>
    /// Phase C: Sum SharedWinningTokensCount napříč co-buyer edges top buyerů tokenu.
    /// Pokud token koupil wallet co je v cluster s 3+ úspěšnými tokens → strong replication signal.
    /// </summary>
    public int ClusterPumpHistoryScore { get; set; }

    /// <summary>Reputation: kolik Trusted walletů koupilo (≥3 → +15 bonus).</summary>
    public int TrustedBuyersCount { get; set; }

    /// <summary>Reputation: kolik Blacklisted walletů koupilo (≥3 → -20 penalty).</summary>
    public int BlacklistedBuyersCount { get; set; }

    // === V7 Narrative Rotace ===

    /// <summary>Klasifikace tokenu podle name/symbol (Narrative enum int). 0 = None.</summary>
    public int NarrativeCategory { get; set; }

    /// <summary>Aplikovaný multiplier 0.7-1.5 z aktuálního narrative state.</summary>
    public decimal NarrativeMultiplier { get; set; }

    /// <summary>Subtotal před narrative multiplierem (V2+V3+V4+V5+V6 + network adjustments). Pro audit.</summary>
    public int Subtotal { get; set; }

    // === Final ===

    /// <summary>FinalScore 0-150 — subtotal × narrative multiplier (V1 = gate, 0 = Skip).</summary>
    public int FinalScore { get; set; }

    /// <summary>Předchozí FinalScore z předchozího aggregator ticku — pro výpočet trend (↗→↘).</summary>
    public int PreviousFinalScore { get; set; }

    /// <summary>Status: 0=Skip, 1=Watch, 2=Signal.</summary>
    public int Status { get; set; }

    /// <summary>Lidsky čitelné shrnutí top signálů (např. "smart cluster + pump similarity").</summary>
    public string? Summary { get; set; }
}
