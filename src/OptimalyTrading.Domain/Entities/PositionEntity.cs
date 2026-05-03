namespace OptimalyTrading.Domain.Entities;

public sealed class PositionEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required Guid TokenId { get; set; }
    public required string TokenTicker { get; set; }

    public DateTimeOffset BoughtAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ClosedAtUtc { get; set; }

    public decimal InvestedSol { get; set; }
    public decimal InvestedUsd { get; set; }
    public decimal EntryPriceUsd { get; set; }
    public decimal CurrentPriceUsd { get; set; }

    public decimal RealizedProfitUsd { get; set; }
    public decimal UnrealizedProfitUsd { get; set; }

    public bool TakeProfit1Hit { get; set; }
    public bool TakeProfit2Hit { get; set; }
    public bool TakeProfit3Hit { get; set; }
    public bool StopLossHit { get; set; }

    public int SmartMoneyExitedCount { get; set; }
    public int SmartMoneyOriginalCount { get; set; }

    public bool IsOpen => ClosedAtUtc is null;
    public decimal Multiplier => EntryPriceUsd == 0 ? 0 : CurrentPriceUsd / EntryPriceUsd;
    public decimal TotalProfit => RealizedProfitUsd + UnrealizedProfitUsd;
    public TimeSpan HoldDuration => (ClosedAtUtc ?? DateTimeOffset.UtcNow) - BoughtAtUtc;
}
