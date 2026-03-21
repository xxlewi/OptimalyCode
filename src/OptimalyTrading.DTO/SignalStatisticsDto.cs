namespace OptimalyTrading.DTO;

public record SignalStatisticsDto
{
    public int TotalSignals { get; init; }
    public int SignalsThisMonth { get; init; }
    public double HitRate { get; init; }
    public double HitRateChange { get; init; }
    public double AvgReturn { get; init; }
    public double AvgReturnChange { get; init; }
    public double SharpeRatio { get; init; }
    public string SharpeRatioTrend { get; init; } = string.Empty;
}
