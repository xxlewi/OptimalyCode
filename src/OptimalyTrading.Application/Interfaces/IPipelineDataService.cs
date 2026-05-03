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

    PipelineStatsDto GetStats();
}
