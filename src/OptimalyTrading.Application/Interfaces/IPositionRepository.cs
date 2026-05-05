using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IPositionRepository
{
    Task<PositionEntity?> GetByMintAsync(string mint, CancellationToken ct = default);
    Task<IReadOnlyList<PositionEntity>> GetOpenAsync(CancellationToken ct = default);
    Task<IReadOnlyList<PositionEntity>> GetRecentAsync(int max, CancellationToken ct = default);
    Task<IReadOnlyList<PositionEntity>> GetClosedSinceAsync(DateTime sinceUtc, CancellationToken ct = default);
    Task<int> CountOpenAsync(CancellationToken ct = default);
    Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default);
    Task<decimal> GetTodayRealizedPnLUsdAsync(CancellationToken ct = default);
    Task AddAsync(PositionEntity entity, CancellationToken ct = default);
    Task UpdateAsync(PositionEntity entity, CancellationToken ct = default);
}
