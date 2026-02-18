#nullable enable

namespace OptimalyTrading.DTO;

public record SectorPerformanceDto
{
    public string Ticker { get; init; } = "";
    public string Name { get; init; } = "";
    public decimal Change { get; init; }
    public decimal Momentum { get; init; }
}
