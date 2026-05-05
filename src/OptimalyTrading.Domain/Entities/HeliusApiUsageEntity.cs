namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Helius RPC usage tracking — bucket per hour s breakdown podle source.
/// Slouží k:
///  - real-time monitoring 10M/měs quoty (Helius Developer plan)
///  - alert při 80% / 95% spotřeby
///  - per-strategy attribution (kdo žere kolik)
///
/// Aggregate row per (BucketAtUtc, Source). Append-only, periodicky flush
/// z in-memory counter (každých 60s).
/// </summary>
public sealed class HeliusApiUsageEntity
{
    public long Id { get; set; }

    /// <summary>Hodinový bucket (zarovnaný na celou hodinu UTC).</summary>
    public DateTime BucketAtUtc { get; set; }

    /// <summary>Zdroj volání: "v1", "v2", "v3", "v5", "smart-money-watcher", "execution", "manual", "other".</summary>
    public string Source { get; set; } = "other";

    /// <summary>Počet RPC calls v tomto bucket+source.</summary>
    public int CallCount { get; set; }

    /// <summary>Počet error responses (≥400).</summary>
    public int ErrorCount { get; set; }
}
