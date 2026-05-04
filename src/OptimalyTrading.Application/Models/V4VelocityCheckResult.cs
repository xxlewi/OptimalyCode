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

    /// <summary>MC (SOL) v době checku — snapshot pro pozdější self-validation.</summary>
    public decimal MarketCapSolAtCheck { get; init; }

    // === Phase C: Buyer identity breakdown ===
    public int SmartBuyersCount5m { get; init; }
    public int WhaleBuysCount5m { get; init; }
    public int SniperBuyersCount5m { get; init; }
    public int DeveloperBuyersCount5m { get; init; }

    // === Phase 4 doc-compliant Liquidity Velocity ===
    public decimal AvgBuyTradeSizeSol { get; init; }
    public int BigTradesCount { get; init; }
    public bool WashTradingDetected { get; init; }
}

/// <summary>
/// Aggregované metriky pro 1m/5m okno — pro porovnání + MC context.
/// Phase doc-compliant V4 Liquidity Velocity:
///  - AvgBuyTradeSizeSol = "vážní investoři vs dust trading"
///  - BigTradesCount = trades > 0.5 SOL (whale signal)
///  - WashTradingDetected = stejné wallets buying+selling, identical amounts, dust dominance
/// </summary>
public sealed record TradeWindowMetrics(
    int TradeCount,
    decimal BuySol,
    decimal SellSol,
    int UniqueBuyers,
    int UniqueSellers,
    decimal LatestMarketCapSol,
    decimal AvgBuyTradeSizeSol,
    int BigTradesCount,
    bool WashTradingDetected);
