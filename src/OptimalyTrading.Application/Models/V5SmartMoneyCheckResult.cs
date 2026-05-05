using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Models;

public sealed class V5SmartMoneyCheckResult
{
    public required string Mint { get; init; }
    public int KolBuysCount { get; init; }
    public int WhaleBuysCount { get; init; }
    public int SmartMoneyBuysCount { get; init; }
    public int SniperBuysCount { get; init; }
    public int DeveloperFlagsCount { get; init; }
    public int TotalSmartBuyers { get; init; }
    public int Score { get; init; }
    public V5Signal Signal { get; init; } = V5Signal.None;
    public string? Notes { get; init; }
    public int DurationMs { get; init; }
    public DateTime CheckedAtUtc { get; init; } = DateTime.UtcNow;

    /// <summary>Detailní list adres co koupili (pro logging/UI).</summary>
    public IReadOnlyList<string> SmartBuyerAddresses { get; init; } = Array.Empty<string>();

    /// <summary>Avg PerformanceScore (0-100) napříč smart buyery — kvalita clusteru.
    /// Wallet s perf 80 váží 8× víc než wallet s perf 10. 0 = žádné perf data nebo žádné smart buyers.</summary>
    public int WeightedSmartScore { get; init; }
}

/// <summary>V3CheckRequest pro V5 chain — analogie V4.</summary>
public sealed record V5CheckRequest(string Mint);
