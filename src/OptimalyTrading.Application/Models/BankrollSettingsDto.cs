using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Models;

public sealed record BankrollSettingsDto
{
    public StrategyMode Mode { get; init; } = StrategyMode.Balanced;

    /// <summary>Základní velikost trade v USD.</summary>
    public decimal BaseTradeUsd { get; init; } = 7.50m;
    /// <summary>Základní velikost trade v SOL (auto-vypočtená z USD).</summary>
    public decimal BaseTradeSol { get; init; } = 0.05m;

    // Per-score scaling multipliers
    public double Scale910 { get; init; } = 2.0;
    public double Scale75_9 { get; init; } = 1.5;
    public double Scale5_75 { get; init; } = 1.0;

    // Daily limits
    public double DailyLossLimitPct { get; init; } = 10.0;
    public int MaxConcurrentPositions { get; init; } = 10;
    public int MaxSlStreak { get; init; } = 5;
    public string TimeWindowFromUtc { get; init; } = "06:00";
    public string TimeWindowToUtc { get; init; } = "23:00";

    // Reserve
    public double ReservePct { get; init; } = 10.0;

    public decimal TradeSizeForScore(double score)
    {
        var multi = score switch
        {
            >= 9 => Scale910,
            >= 7.5 => Scale75_9,
            >= 5 => Scale5_75,
            _ => 0
        };
        return BaseTradeUsd * (decimal)multi;
    }

    public static BankrollSettingsDto Preset(StrategyMode mode) => mode switch
    {
        StrategyMode.Conservative => new BankrollSettingsDto
        {
            Mode = StrategyMode.Conservative,
            BaseTradeUsd = 5m, BaseTradeSol = 0.033m,
            Scale910 = 2.0, Scale75_9 = 1.2, Scale5_75 = 1.0,
            DailyLossLimitPct = 5,
            MaxConcurrentPositions = 5,
            MaxSlStreak = 3,
            ReservePct = 15
        },
        StrategyMode.Balanced => new BankrollSettingsDto
        {
            Mode = StrategyMode.Balanced,
            BaseTradeUsd = 7.50m, BaseTradeSol = 0.05m,
            Scale910 = 2.0, Scale75_9 = 1.5, Scale5_75 = 1.0,
            DailyLossLimitPct = 10,
            MaxConcurrentPositions = 10,
            MaxSlStreak = 5,
            ReservePct = 10
        },
        StrategyMode.Aggressive => new BankrollSettingsDto
        {
            Mode = StrategyMode.Aggressive,
            BaseTradeUsd = 15m, BaseTradeSol = 0.10m,
            Scale910 = 2.5, Scale75_9 = 1.8, Scale5_75 = 1.2,
            DailyLossLimitPct = 20,
            MaxConcurrentPositions = 20,
            MaxSlStreak = 8,
            ReservePct = 5
        },
        _ => new BankrollSettingsDto { Mode = StrategyMode.Custom }
    };
}
