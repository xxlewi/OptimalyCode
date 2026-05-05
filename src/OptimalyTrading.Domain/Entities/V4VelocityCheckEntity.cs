namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// V4 Velocity check — periodicky snapshot momentum metrik per token.
/// Score 0-10 = vic = lepsi momentum (opacne nez V1-V3).
/// Worker spousti every 30s pro tracked mints (top 50 LRU pool).
/// </summary>
public sealed class V4VelocityCheckEntity
{
    public long Id { get; set; }

    /// <summary>Token mint pro ktery V4 pocitame.</summary>
    public string Mint { get; set; } = "";

    /// <summary>Čas dokončení V4 checku (UTC). Partition column pro budoucí hypertable.</summary>
    public DateTime CheckedAtUtc { get; set; }

    /// <summary>Count tradů v 5min okně.</summary>
    public int TradeCount5m { get; set; }

    /// <summary>SOL inflow z buys v 5min.</summary>
    public decimal BuySol5m { get; set; }

    /// <summary>SOL outflow z sells v 5min.</summary>
    public decimal SellSol5m { get; set; }

    /// <summary>Buy/sell ratio (BuySol / SellSol). 0 pokud SellSol == 0.</summary>
    public decimal BuySellRatio5m { get; set; }

    /// <summary>Unique buyers v 5min.</summary>
    public int UniqueBuyers5m { get; set; }

    /// <summary>Unique sellers v 5min.</summary>
    public int UniqueSellers5m { get; set; }

    /// <summary>Trades per minute v 5min okně.</summary>
    public decimal TradesPerMinute5m { get; set; }

    /// <summary>Acceleration faktor: unique buyers 1m / unique buyers 5m × 5 (normalized).</summary>
    public decimal BuyerAcceleration { get; set; }

    /// <summary>SOL inflow trend: BuySol 1m × 5 / BuySol 5m. > 1 = acceleration.</summary>
    public decimal SolInflowTrend { get; set; }

    /// <summary>Velocity score 0-10. Vyšší = lepší momentum.</summary>
    public int Score { get; set; }

    /// <summary>Bitmaska V4Signal flagů.</summary>
    public int Signal { get; set; }

    /// <summary>Volitelná nota pro debugging.</summary>
    public string? Notes { get; set; }

    /// <summary>Doba výpočtu v ms.</summary>
    public int DurationMs { get; set; }

    // === Self-validation (Vlna 3) — V4BacktestWorker plní zpětně po 1h ===

    /// <summary>
    /// MarketCap (SOL) v době tohoto V4 checku — snapshot pro pozdější delta calc.
    /// Pochází z TradeWindowMetrics.LatestMarketCapSol.
    /// </summary>
    public decimal MarketCapSolAtCheck { get; set; }

    /// <summary>
    /// Procentní změna MC po 1h od checku (current_mc / mc_at_check - 1) * 100.
    /// Null = ještě neověřeno (worker plní 60+ min starym checks).
    /// </summary>
    public decimal? OutcomeMcDeltaPct1h { get; set; }

    /// <summary>
    /// Outcome klasifikace po 1h: 0=NotValidated (worker ještě nezpracoval), 1=Pump (+30%),
    /// 2=Neutral (-30..+30%), 3=Dump (-30%), 4=Unknown (validation proběhla bez dat).
    /// V4BacktestWorker filtruje na <c>OutcomeStatus1h == 0</c> aby pickoval jen nezpracované.
    /// </summary>
    public int OutcomeStatus1h { get; set; }

    // === Phase C: Buyer identity breakdown (z smart_wallets lookup) ===

    /// <summary>Počet smart money buyerů v 5m okně.</summary>
    public int SmartBuyersCount5m { get; set; }

    /// <summary>Počet whale buyerů.</summary>
    public int WhaleBuyersCount5m { get; set; }

    /// <summary>Počet sniper bot buyerů (bots = penalizováno).</summary>
    public int SniperBuyersCount5m { get; set; }

    /// <summary>Počet developer buyerů (rugger sub-wallets nakupující — alarm).</summary>
    public int DeveloperBuyersCount5m { get; set; }

    // === Phase 4 doc-compliant Liquidity Velocity ===

    /// <summary>Avg buy trade size SOL — vážní investoři vs dust trading.</summary>
    public decimal AvgBuyTradeSizeSol { get; set; }

    /// <summary>Počet velkých tradů (>0.5 SOL) v 5m okně.</summary>
    public int BigTradesCount5m { get; set; }

    /// <summary>True = detected wash trading patterns (round trips + identical amounts + dust).</summary>
    public bool WashTradingDetected { get; set; }
}
