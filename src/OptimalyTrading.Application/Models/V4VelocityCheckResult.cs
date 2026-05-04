using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Models;

public sealed class V4VelocityCheckResult
{
    public required string Mint { get; init; }
    public int TradeCount5m { get; init; }
    public decimal BuySol5m { get; init; }
    public decimal SellSol5m { get; init; }
    public decimal BuySellRatio5m { get; init; }
    public int UniqueBuyers5m { get; init; }
    public int UniqueSellers5m { get; init; }
    public decimal TradesPerMinute5m { get; init; }
    public decimal BuyerAcceleration { get; init; }
    public decimal SolInflowTrend { get; init; }
    public int Score { get; init; }
    public V4Signal Signal { get; init; } = V4Signal.None;
    public string? Notes { get; init; }
    public int DurationMs { get; init; }
    public DateTime CheckedAtUtc { get; init; } = DateTime.UtcNow;
}

/// <summary>
/// Aggregované metriky pro 1m okno — pro porovnání proti 5m base (acceleration calc).
/// </summary>
public sealed record TradeWindowMetrics(int TradeCount, decimal BuySol, decimal SellSol, int UniqueBuyers, int UniqueSellers);
