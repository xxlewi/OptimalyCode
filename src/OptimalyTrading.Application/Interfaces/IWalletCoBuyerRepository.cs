using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IWalletCoBuyerRepository
{
    Task<int> CountAsync(CancellationToken ct = default);

    /// <summary>Bulk upsert edges po cluster builder ticku.</summary>
    Task UpsertBatchAsync(IEnumerable<WalletCoBuyerEdgeEntity> edges, CancellationToken ct = default);

    /// <summary>Najde top connections pro daný wallet (kdo s ním často kupuje).</summary>
    Task<IReadOnlyList<WalletCoBuyerEdgeEntity>> GetEdgesForWalletAsync(string address, int max, CancellationToken ct = default);

    /// <summary>Najde edges s vysokým win rate (collaborating smart traders).</summary>
    Task<IReadOnlyList<WalletCoBuyerEdgeEntity>> GetTopWinningPairsAsync(int max, CancellationToken ct = default);

    /// <summary>Distinct wallets co mají alespoň jeden meaningful edge (3+ shared tokens).</summary>
    Task<IReadOnlyList<string>> GetWalletsInClustersAsync(int minSharedTokens, CancellationToken ct = default);
}
