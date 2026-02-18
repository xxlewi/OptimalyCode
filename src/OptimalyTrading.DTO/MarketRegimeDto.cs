#nullable enable

using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.DTO;

public record MarketRegimeDto
{
    public MarketRegimeType RegimeType { get; init; }
    public decimal VIX { get; init; }
    public decimal VIXChange { get; init; }
    public decimal SPY { get; init; }
    public decimal SPYChange { get; init; }
    public decimal DXY { get; init; }
    public decimal DXYChange { get; init; }
}
