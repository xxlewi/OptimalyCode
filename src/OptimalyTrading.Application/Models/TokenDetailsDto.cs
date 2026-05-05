namespace OptimalyTrading.Application.Models;

/// <summary>
/// Komplet detail tokenu — agregát pro Token detail stránku.
/// Drag z DB jednou per request (TokenProfile + V4 history + decision + events timeline).
/// </summary>
public sealed record TokenDetailsDto
{
    public required TokenDto Token { get; init; }

    /// <summary>Score evolution z V4 checks (last 200, chronologically).</summary>
    public IReadOnlyList<ScoreSnapshotDto> ScoreHistory { get; init; } = Array.Empty<ScoreSnapshotDto>();

    /// <summary>Events timeline: create, V1 check, V4 checks, decision.</summary>
    public IReadOnlyList<PipelineEventDto> Events { get; init; } = Array.Empty<PipelineEventDto>();

    /// <summary>Decision log entry pokud token přešel do Signal/Watch.</summary>
    public DecisionRecordDto? Decision { get; init; }
}
