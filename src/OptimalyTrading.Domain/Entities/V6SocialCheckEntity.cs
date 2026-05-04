namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// V6 Social check — per token social presence z DexScreener API.
/// Identifies established projects (multi-channel) vs anonymní pump.fun spam.
/// </summary>
public sealed class V6SocialCheckEntity
{
    public long Id { get; set; }

    public string Mint { get; set; } = "";

    public DateTime CheckedAtUtc { get; set; }

    /// <summary>Twitter handle URL nebo null.</summary>
    public string? TwitterUrl { get; set; }

    /// <summary>Telegram link nebo null.</summary>
    public string? TelegramUrl { get; set; }

    /// <summary>Website URL nebo null.</summary>
    public string? WebsiteUrl { get; set; }

    /// <summary>DexScreener labels (např. "verified", "community").</summary>
    public string? Labels { get; set; }

    /// <summary>True pokud DexScreener vrátil data o tokenu (= existuje DEX pair).</summary>
    public bool HasDexScreenerPair { get; set; }

    /// <summary>24h volume USD z DexScreener (proxy social attention).</summary>
    public decimal? Volume24hUsd { get; set; }

    /// <summary>Social score 0-10 podle counts a established markers.</summary>
    public int Score { get; set; }

    /// <summary>V6Signal bitmask.</summary>
    public int Signal { get; set; }

    public string? Notes { get; set; }

    public int DurationMs { get; set; }
}
