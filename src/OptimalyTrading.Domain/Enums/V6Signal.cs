namespace OptimalyTrading.Domain.Enums;

/// <summary>
/// V6 Social signal flags — DexScreener / Birdeye social metrics + scraping.
/// </summary>
[Flags]
public enum V6Signal
{
    None = 0,

    /// <summary>Token má Twitter handle (DexScreener metadata).</summary>
    HasTwitter = 1 << 0,

    /// <summary>Token má Telegram link.</summary>
    HasTelegram = 1 << 1,

    /// <summary>Token má website.</summary>
    HasWebsite = 1 << 2,

    /// <summary>Token má více social channels (3+ links) — established project pattern.</summary>
    MultiChannel = 1 << 3,

    /// <summary>Volume 24h $1K-$10K (early traction +1).</summary>
    VolumeEarly = 1 << 4,

    /// <summary>Volume 24h $10K-$50K (notable +2).</summary>
    VolumeNotable = 1 << 5,

    /// <summary>Volume 24h $50K-$100K (strong +3).</summary>
    VolumeStrong = 1 << 6,

    /// <summary>Volume 24h $100K+ (mainstream +4, replaces lower tiers).</summary>
    VolumeMainstream = 1 << 7,

    /// <summary>Buy/sell ratio 24h > 1.5 (buying pressure +1).</summary>
    BuyPressure = 1 << 8,

    /// <summary>Price 24h +50% nebo víc (recent pump signal +1).</summary>
    Pumping = 1 << 9,

    /// <summary>Price 24h -50% nebo víc (dump warning -2).</summary>
    Dumping = 1 << 10,

    /// <summary>Liquidity USD &gt; $5K (tradable +1).</summary>
    Liquid = 1 << 11,

    /// <summary>DexScreener labels — verified / community.</summary>
    Verified = 1 << 16,

    /// <summary>Žádná social presence detekována (default — most pump.fun tokens).</summary>
    NoSocial = 1 << 12,

    /// <summary>DexScreener API selhal nebo neznal token.</summary>
    DataUnavailable = 1 << 13
}
