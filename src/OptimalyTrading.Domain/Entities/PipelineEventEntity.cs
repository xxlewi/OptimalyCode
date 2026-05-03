namespace OptimalyTrading.Domain.Entities;

public sealed class PipelineEventEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required Guid TokenId { get; set; }
    public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public required string Description { get; set; }
    public required string Category { get; set; }
}
