namespace OptimalyTrading.DTO;

public record PerformanceDataDto
{
    public List<string> Months { get; init; } = new();
    public List<decimal> TotalReturns { get; init; } = new();
    public Dictionary<string, List<decimal>> ScreenReturns { get; init; } = new();
}
