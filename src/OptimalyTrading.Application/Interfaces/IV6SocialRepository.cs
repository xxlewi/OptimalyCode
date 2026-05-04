using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IV6SocialRepository
{
    Task<int> CountAsync(CancellationToken ct = default);

    Task AddAsync(V6SocialCheckEntity entity, CancellationToken ct = default);

    Task<V6SocialCheckEntity?> GetLatestForMintAsync(string mint, CancellationToken ct = default);

    Task<IReadOnlyList<V6SocialCheckEntity>> GetRecentAsync(int max, CancellationToken ct = default);

    /// <summary>Tokens které ještě neměli V6 check (pro worker batch).</summary>
    Task<IReadOnlyList<string>> GetUntrackedMintsAsync(IReadOnlyList<string> candidates, CancellationToken ct = default);

    Task<(int Low, int Mid, int High)> GetScoreBucketsAsync(int sinceHours, CancellationToken ct = default);
}
