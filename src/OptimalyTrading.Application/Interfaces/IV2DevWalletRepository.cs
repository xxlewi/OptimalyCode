using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IV2DevWalletRepository
{
    Task AddAsync(V2DevWalletCheckEntity entity, CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default);

    /// <summary>Počet checků skore >= threshold za posledních N hodin.</summary>
    Task<int> CountByScoreSinceAsync(DateTime sinceUtc, int minScore, CancellationToken ct = default);

    Task<IReadOnlyList<V2DevWalletCheckEntity>> GetRecentAsync(int max, CancellationToken ct = default);

    /// <summary>Distribuce score buckets (0-3, 4-6, 7-10) za posledních N hodin.</summary>
    Task<(int Low, int Mid, int High)> GetScoreBucketsAsync(int sinceHours, CancellationToken ct = default);
}
