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
    Exception = 1 << 13
}
