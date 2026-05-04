using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface ITokenSimilarityRepository
{
    Task<int> CountAsync(CancellationToken ct = default);

    Task UpsertBatchAsync(IEnumerable<TokenSimilarityEdgeEntity> edges, CancellationToken ct = default);

    /// <summary>Top similar tokens k danému tokenu (community signal).</summary>
    Task<IReadOnlyList<TokenSimilarityEdgeEntity>> GetSimilarAsync(string mint, int max, CancellationToken ct = default);

    /// <summary>Top edges where one side pumped (follow-the-money signal).</summary>
    Task<IReadOnlyList<TokenSimilarityEdgeEntity>> GetPumpRelatedAsync(int max, CancellationToken ct = default);
}
