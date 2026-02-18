#nullable enable

using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.DTO;

public record AlertDto
{
    public int Id { get; init; }
    public string Title { get; init; } = "";
    public string Message { get; init; } = "";
    public DateTime TriggeredAt { get; init; }
    public string TriggeredAtFormattedText { get; init; } = "";
    public bool IsRead { get; init; }
    public AlertChannel Channel { get; init; }
    public string? RelatedTicker { get; init; }
}
