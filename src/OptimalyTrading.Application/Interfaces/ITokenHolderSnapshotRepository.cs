using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface ITokenHolderSnapshotRepository
{
    /// <summary>Bulk insert top 20 holders per snapshot.</summary>
    Task AddBatchAsync(IEnumerable<TokenHolderSnapshotEntity> snapshots, CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    /// <summary>Latest snapshot pro daný mint (pro UI/debug).</summary>
    Task<IReadOnlyList<TokenHolderSnapshotEntity>> GetLatestForMintAsync(string mint, CancellationToken ct = default);

    /// <summary>Recent snapshots napříč všemi tokeny (UI tabulka).</summary>
    Task<IReadOnlyList<TokenHolderSnapshotEntity>> GetRecentAsync(int max, CancellationToken ct = default);
}
