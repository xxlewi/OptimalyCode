using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IV1SecurityCheckRepository
{
    Task AddAsync(V1SecurityCheckEntity entity, CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    Task<int> CountPassedAsync(CancellationToken ct = default);

    Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default);

    Task<int> CountPassedSinceAsync(DateTime sinceUtc, CancellationToken ct = default);

    Task<IReadOnlyList<V1SecurityCheckEntity>> GetRecentAsync(int max, CancellationToken ct = default);

    /// <summary>Agregace FailReasons mask → count za posledních N hodin (pro analytics dashboard).</summary>
    Task<IReadOnlyDictionary<int, int>> GetFailReasonDistributionAsync(int sinceHours, CancellationToken ct = default);
}
