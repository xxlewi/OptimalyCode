namespace OptimalyTrading.Domain.Enums;

/// <summary>
/// V4 Velocity signaly. Flags = muze byt vic signalu zaroven (positive + negative).
/// V4 score je opacna logika nez V1-V3: vic signal = lepsi momentum.
/// </summary>
[Flags]
public enum V4Signal
{
    None = 0,

    /// <summary>Buy/sell SOL ratio > 5 (extreme buying pressure +3).</summary>
    ExtremeBuyingPressure = 1 << 0,

    /// <summary>Buy/sell ratio > 2 (strong buying +2).</summary>
    StrongBuyingPressure = 1 << 1,

    /// <summary>Buy/sell ratio > 1.2 (mild buying +1).</summary>
    MildBuyingPressure = 1 << 2,

    /// <summary>Buy/sell ratio < 0.5 (selling pressure -2).</summary>
    SellingPressure = 1 << 3,

    /// <summary>Trade frequency > 20/min (very active +2).</summary>
    VeryActiveTrading = 1 << 4,

    /// <summary>Trade frequency > 10/min (active +1).</summary>
    ActiveTrading = 1 << 5,

    /// <summary>Trade frequency < 1/min (dying -2).</summary>
    DyingTrading = 1 << 6,

    /// <summary>Unique buyers acceleration (1m vs 5m) > 1.5x (+2).</summary>
    AcceleratingMomentum = 1 << 7,

    /// <summary>Unique buyers acceleration > 1.0x (+1).</summary>
    GrowingMomentum = 1 << 8,

    /// <summary>Acceleration < 0.5x (decelerating -2).</summary>
    DeceleratingMomentum = 1 << 9,

    /// <summary>SOL inflow trend (1m vs 5m ratio) > 2 (acceleration +2).</summary>
    AcceleratingInflow = 1 << 10,

    /// <summary>SOL inflow trend < 0.5 (-2).</summary>
    DecreasingInflow = 1 << 11,

    /// <summary>Žádná data v sledovaném okně — token bez tradů.</summary>
    NoData = 1 << 12,

    /// <summary>Exception během DB query nebo aggregation.</summary>
    Exception = 1 << 13,

    /// <summary>Total buy SOL v 5m okně pod threshold — micro-volume noise (-1, no buy bonus).</summary>
    MicroVolume = 1 << 14,

    /// <summary>Total buy SOL nad threshold — institucionální/whale level (+1).</summary>
    HighVolume = 1 << 15,

    /// <summary>Trade count v 5m pod threshold — statistically insignificant pro accel/inflow (acceleration metrics se ignorují).</summary>
    InsufficientData = 1 << 16,

    /// <summary>Token byl tracked již min consistency window a má konzistentní activity (>= 3 checků s daty) — bonus +1.</summary>
    ConsistentActivity = 1 << 17,

    /// <summary>Market cap v "growth zone" (např. 30-1000 SOL) — sweet spot pro upside, bonus +1.</summary>
    OptimalMarketCap = 1 << 18,

    /// <summary>Market cap pod minimem (fresh BC, &lt; 30 SOL) — vysoké riziko, žádný bonus za momentum.</summary>
    LowMarketCap = 1 << 19,

    /// <summary>Market cap nad maximem (post-viral, &gt; 1000 SOL) — limited upside, žádný bonus.</summary>
    HighMarketCap = 1 << 20,

    // === Phase C: Buyer identity ===

    /// <summary>2+ smart money buyers — strong cluster confirmation (+2).</summary>
    SmartCluster = 1 << 21,

    /// <summary>Většina buyerů jsou sniper bots — discount momentum (-1, multiplier).</summary>
    BotDominated = 1 << 22,

    /// <summary>1+ developer buyer (sub-wallet pumping vlastní/cizí token — alarm) (-2).</summary>
    DeveloperBuying = 1 << 23,

    // === Phase 4 doc-compliant Liquidity Velocity flags ===

    /// <summary>Avg buy trade size > 0.5 SOL — vážní investoři (+2).</summary>
    WhaleAvgTradeSize = 1 << 24,

    /// <summary>Avg buy trade size 0.1-0.5 SOL — mixed (+1).</summary>
    HealthyAvgTradeSize = 1 << 25,

    /// <summary>3+ velkých tradů (>0.5 SOL) v okně — strong commitment (+1).</summary>
    BigTradesPresent = 1 << 26,

    /// <summary>Wash trading detected (round-trips, identical amounts, dust dominance) — penalty (-2).</summary>
    WashTrading = 1 << 27
}
