using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IV4VelocityRepository
{
    Task AddAsync(V4VelocityCheckEntity entity, CancellationToken ct = default);
    Task<int> CountAsync(CancellationToken ct = default);
    Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default);
    Task<int> CountByScoreSinceAsync(DateTime sinceUtc, int minScore, CancellationToken ct = default);
    Task<IReadOnlyList<V4VelocityCheckEntity>> GetRecentAsync(int max, CancellationToken ct = default);
    Task<(int Low, int Mid, int High)> GetScoreBucketsAsync(int sinceHours, CancellationToken ct = default);

    /// <summary>
    /// Počet úspěšných V4 checků pro mint v daném okně (kde TradeCount5m &gt; 0).
    /// Používá se pro ConsistentActivity bonus — token tracked víc checků s reálnými tradami.
    /// </summary>
    Task<int> CountChecksWithDataSinceAsync(string mint, DateTime sinceUtc, CancellationToken ct = default);
}
