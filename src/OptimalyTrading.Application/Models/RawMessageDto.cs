namespace OptimalyTrading.Application.Models;

/// <summary>Raw message zachycená z external WebSocket — debug/inspection účel.</summary>
public sealed record RawMessageDto
{
    public required DateTimeOffset ReceivedAtUtc { get; init; }
    public required string Json { get; init; }
    public required string Source { get; init; }
}
