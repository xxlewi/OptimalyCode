namespace OptimalyTrading.Application.Models;

public sealed record PositionDto
{
    public required Guid Id { get; init; }
    public required Guid TokenId { get; init; }
    public required string Ticker { get; init; }

    public required DateTimeOffset BoughtAtUtc { get; init; }
    public DateTimeOffset? ClosedAtUtc { get; init; }
    public bool IsOpen => ClosedAtUtc is null;

    public required decimal InvestedUsd { get; init; }
    public required decimal EntryPriceUsd { get; init; }
    public required decimal CurrentPriceUsd { get; init; }

    public decimal RealizedProfitUsd { get; init; }
    public decimal UnrealizedProfitUsd { get; init; }

    public bool TakeProfit1Hit { get; init; }
    public bool TakeProfit2Hit { get; init; }
    public bool TakeProfit3Hit { get; init; }
    public bool StopLossHit { get; init; }
    /// <summary>True když poslední exit byl time-based (4h+ hold bez 1.2× peak).
    /// Internally se sdílí s StopLossHit=true, ale Notes obsahují "time-exit" prefix.</summary>
    public bool IsTimeExit { get; init; }

    /// <summary>True když poslední exit byl trailing stop (peak ≥ aktivace, current padl pod peak × drawdown).
    /// Sdílí StopLossHit=true, ale Notes obsahují "trail-exit" prefix. Visualizace: 📈.</summary>
    public bool IsTrailExit { get; init; }

    public int SmartMoneyExitedCount { get; init; }
    public int SmartMoneyOriginalCount { get; init; }

    public decimal Multiplier => EntryPriceUsd == 0 ? 0 : CurrentPriceUsd / EntryPriceUsd;
    public decimal TotalProfit => RealizedProfitUsd + UnrealizedProfitUsd;
    public decimal ProfitPercent => InvestedUsd == 0 ? 0 : (TotalProfit / InvestedUsd) * 100;
    public TimeSpan HoldDuration => (ClosedAtUtc ?? DateTimeOffset.UtcNow) - BoughtAtUtc;

    public string HoldDurationDisplay
    {
        get
        {
            var d = HoldDuration;
            if (d.TotalMinutes < 60) return $"{(int)d.TotalMinutes}m";
            if (d.TotalHours < 24) return $"{(int)d.TotalHours}h {d.Minutes}m";
            return $"{(int)d.TotalDays}d {d.Hours}h";
        }
    }
}
