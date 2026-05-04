using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface ITokenProfileRepository
{
    Task<int> CountAsync(CancellationToken ct = default);

    Task<int> CountByStatusSinceAsync(int status, DateTime sinceUtc, CancellationToken ct = default);

    Task UpsertBatchAsync(IEnumerable<TokenProfileEntity> profiles, CancellationToken ct = default);

    Task<TokenProfileEntity?> GetByMintAsync(string mint, CancellationToken ct = default);

    /// <summary>Top tokens by FinalScore — master "buy candidates" view.</summary>
    Task<IReadOnlyList<TokenProfileEntity>> GetTopByFinalScoreAsync(int max, int minScore, CancellationToken ct = default);

    /// <summary>Recent profiles (newest first) pro UI live dashboard.</summary>
    Task<IReadOnlyList<TokenProfileEntity>> GetRecentAsync(int max, CancellationToken ct = default);
}
