namespace OptimalyTrading.Application.Models;

public sealed record PipelineEventDto
{
    public required DateTimeOffset OccurredAtUtc { get; init; }
    public required string Description { get; init; }
    public required string Category { get; init; }
}
