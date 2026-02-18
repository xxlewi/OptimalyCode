#nullable enable

using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.DTO;

public record EconomicEventDto
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public DateTime EventDateTime { get; init; }
    public string EventDateTimeText { get; init; } = "";
    public EventImpact Impact { get; init; }
    public string Currency { get; init; } = "";
    public string[] AffectedMarkets { get; init; } = Array.Empty<string>();
}
