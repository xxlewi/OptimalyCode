using OptimalyTrading.Application.Models;

namespace OptimalyTrading.Application.Interfaces;

public interface IPipelineDataService
{
    event Action? OnPipelineUpdated;

    IReadOnlyList<TokenDto> GetTokensInStage(Domain.Enums.PipelineStage stage);
    IReadOnlyList<TokenDto> GetAllPipelineTokens();
    TokenDto? GetTokenById(Guid id);
    IReadOnlyList<ScoreSnapshotDto> GetScoreHistory(Guid tokenId);
    IReadOnlyList<PipelineEventDto> GetEvents(Guid tokenId);

    IReadOnlyList<PositionDto> GetActivePositions();
    IReadOnlyList<PositionDto> GetClosedPositions();
    PositionDto? GetPositionById(Guid id);

    /// <summary>Historie všech rozhodnutí (decisions) s post-hoc rating.</summary>
    IReadOnlyList<DecisionRecordDto> GetDecisionHistory();

    PipelineStatsDto GetStats();

    /// <summary>Async detail per mint — DB lookup, použít v Token.razor.</summary>
    Task<TokenDetailsDto?> GetTokenDetailsAsync(string mint, CancellationToken ct = default);
}
