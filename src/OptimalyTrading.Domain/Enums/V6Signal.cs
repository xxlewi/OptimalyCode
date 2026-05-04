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

    /// <summary>Trending na DexScreener (vysoký volume placement).</summary>
    Trending = 1 << 4,

    /// <summary>DexScreener labels — verified / community.</summary>
    Verified = 1 << 5,

    /// <summary>Žádná social presence detekována (default — most pump.fun tokens).</summary>
    NoSocial = 1 << 12,

    /// <summary>DexScreener API selhal nebo neznal token.</summary>
    DataUnavailable = 1 << 13
}
