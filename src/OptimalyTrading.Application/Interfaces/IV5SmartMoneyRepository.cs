using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IV5SmartMoneyRepository
{
    Task AddAsync(V5SmartMoneyCheckEntity entity, CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
    Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default);
    Task<int> CountByScoreSinceAsync(DateTime sinceUtc, int minScore, CancellationToken ct = default);
    Task<IReadOnlyList<V5SmartMoneyCheckEntity>> GetRecentAsync(int max, CancellationToken ct = default);
    Task<(int Low, int Mid, int High)> GetScoreBucketsAsync(int sinceHours, CancellationToken ct = default);

    /// <summary>Top hits by score — pro UI "best smart money detections" panel.</summary>
    Task<IReadOnlyList<V5SmartMoneyCheckEntity>> GetTopByScoreAsync(int max, int minScore = 1, CancellationToken ct = default);
}
