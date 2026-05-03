namespace OptimalyTrading.Application.Models;

public sealed record BankrollDto
{
    /// <summary>SOL hotovost (mimo aktivní pozice).</summary>
    public decimal SolBalance { get; init; }
    /// <summary>USDC hotovost.</summary>
    public decimal UsdcBalance { get; init; }
    /// <summary>USD hodnota SOL při aktuálním kurzu.</summary>
    public decimal SolPriceUsd { get; init; } = 150m;
    /// <summary>Aktuálně investováno v aktivních pozicích (USD).</summary>
    public decimal InPositionsUsd { get; init; }
    /// <summary>Realizovaný P&L dnes (USD).</summary>
    public decimal TodayPnLUsd { get; init; }
    /// <summary>Reserve fund (untouchable, USD).</summary>
    public decimal ReserveUsd { get; init; }

    public decimal SolValueUsd => SolBalance * SolPriceUsd;
    public decimal CashUsd => SolValueUsd + UsdcBalance;
    public decimal TotalUsd => CashUsd + InPositionsUsd;
    public decimal AvailableUsd => Math.Max(0, CashUsd - ReserveUsd);
    public decimal DrawdownPct => StartingBankrollUsd > 0
        ? (TotalUsd - StartingBankrollUsd) / StartingBankrollUsd * 100m
        : 0;
    public decimal StartingBankrollUsd { get; init; } = 300m;
}
