using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IWalletPerformanceRepository
{
    Task<int> CountAsync(CancellationToken ct = default);

    /// <summary>Bulk lookup map (address → entity) pro O(1) per-wallet enrichment.</summary>
    Task<IReadOnlyDictionary<string, WalletPerformanceEntity>> GetMapAsync(CancellationToken ct = default);

    Task<WalletPerformanceEntity?> GetByAddressAsync(string address, CancellationToken ct = default);

    /// <summary>Top N performers by composite score (UI panel).</summary>
    Task<IReadOnlyList<WalletPerformanceEntity>> GetTopByScoreAsync(int max, CancellationToken ct = default);

    /// <summary>Bulk upsert (recompute z trackeru).</summary>
    Task UpsertBatchAsync(IEnumerable<WalletPerformanceEntity> entities, CancellationToken ct = default);
}
