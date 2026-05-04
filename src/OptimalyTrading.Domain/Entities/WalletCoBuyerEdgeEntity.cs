namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Graph edge — pair walletů co kupili stejné tokeny.
/// Slouží k detekci organized groups (smart clusters, wash trading rings, rug rings).
///
/// Identifikace:
///  - WalletA &lt; WalletB (alfabeticky) — unique pair (no duplicates)
///  - SharedTokensCount — kolik distinct tokenů kupili oba
///  - SharedWinningTokensCount — kolik z těch tokenů byly V4 Pump (predictive)
///
/// Pair s vysokým SharedWinningTokensCount = collaborating smart traders.
/// Pair s vysokým SharedTokensCount but 0 wins = wash trading or unlucky cluster.
/// </summary>
public sealed class WalletCoBuyerEdgeEntity
{
    public long Id { get; set; }

    /// <summary>Wallet A (lexikograficky &lt; Wallet B).</summary>
    public string WalletA { get; set; } = "";

    /// <summary>Wallet B.</summary>
    public string WalletB { get; set; } = "";

    /// <summary>Kolik distinct tokenů kupili oba.</summary>
    public int SharedTokensCount { get; set; }

    /// <summary>Kolik z shared tokenů bylo V4 Pump (winning).</summary>
    public int SharedWinningTokensCount { get; set; }

    /// <summary>Naposledy aktualizováno.</summary>
    public DateTime LastUpdatedAtUtc { get; set; }
}
