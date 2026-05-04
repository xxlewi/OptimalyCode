using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IV3HoldersRepository
{
    Task AddAsync(V3HoldersCheckEntity entity, CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default);

    Task<int> CountByScoreSinceAsync(DateTime sinceUtc, int minScore, CancellationToken ct = default);

    Task<IReadOnlyList<V3HoldersCheckEntity>> GetRecentAsync(int max, CancellationToken ct = default);

    Task<(int Low, int Mid, int High)> GetScoreBucketsAsync(int sinceHours, CancellationToken ct = default);
}
