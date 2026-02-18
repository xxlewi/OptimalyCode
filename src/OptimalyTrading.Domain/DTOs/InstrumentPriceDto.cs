#nullable enable

using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.DTOs;

public record InstrumentPriceDto
{
    public string Ticker { get; init; } = "";
    public string Name { get; init; } = "";
    public decimal Price { get; init; }
    public decimal Change { get; init; }
    public decimal ChangePercent { get; init; }
    public decimal DayHigh { get; init; }
    public decimal DayLow { get; init; }
    public SignalDirection SignalDirection { get; init; }
    public List<decimal>? SparklineData { get; init; }

    public bool IsPositive => Change > 0;
}
