namespace OptimalyTrading.Application.Models;

/// <summary>Aktuální stav dnešního obchodního dne s ohledem na limity.</summary>
public sealed record DailyStateDto
{
    public int TradesToday { get; init; }
    public int CurrentSlStreak { get; init; }
    public int ActivePositionCount { get; init; }
    public decimal TodayPnLUsd { get; init; }
    public decimal TodayMaxLossUsd { get; init; }
    public bool IsPaused { get; init; }

    /// <summary>Kolik z daily loss budgetu zbývá v procentech (100 = full, 0 = vyčerpáno).</summary>
    public double LossBudgetLeftPct => TodayMaxLossUsd <= 0 ? 100 :
        TodayPnLUsd >= 0 ? 100 :
        Math.Max(0, (1 - (double)(-TodayPnLUsd / TodayMaxLossUsd)) * 100);

    public bool DailyLossLimitHit => TodayPnLUsd < 0 && TodayPnLUsd <= -TodayMaxLossUsd;
    public bool SlStreakHit(int maxStreak) => CurrentSlStreak >= maxStreak;
    public bool MaxConcurrentHit(int maxConcurrent) => ActivePositionCount >= maxConcurrent;
}
