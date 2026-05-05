using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IWalletFunderRepository
{
    Task<int> CountAsync(CancellationToken ct = default);

    /// <summary>Wallets co ještě nebyly tracked — pro worker queue.</summary>
    Task<IReadOnlyList<string>> GetUntrackedWalletsAsync(IReadOnlyList<string> candidates, CancellationToken ct = default);

    Task UpsertAsync(WalletFunderEdgeEntity edge, CancellationToken ct = default);

    /// <summary>
    /// Detect rug rings — funders s ≥ minRingSize tracked recipients (z Developer kategorie).
    /// Vrací: funder address → count tracked Developer recipients.
    /// </summary>
    Task<IReadOnlyDictionary<string, int>> DetectRugRingFundersAsync(int minRingSize, CancellationToken ct = default);

    /// <summary>Fundery pro daný wallet (pokud tracked).</summary>
    Task<WalletFunderEdgeEntity?> GetFunderForAsync(string wallet, CancellationToken ct = default);

    /// <summary>Batch lookup funderů pro list walletů (V3 rug ring detection).</summary>
    Task<IReadOnlyDictionary<string, string>> GetFundersForAsync(IReadOnlyList<string> wallets, CancellationToken ct = default);
}
