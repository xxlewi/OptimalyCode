namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Graph edge — pair tokenů s overlapping buyers.
/// "Stejní lidé co kupují A taky kupují B" = community / follow-the-money signal.
///
/// Identifikace:
///  - TokenA &lt; TokenB (alfabeticky) — unique pair
///  - SharedBuyersCount — kolik distinct walletů kupilo oba tokeny
///  - JaccardSimilarity — |A∩B| / |A∪B| (0-1) — normalizovaný overlap
///  - TokenAOutcome — V4 outcome tokenA (pro signal "kupují tokeny stejní lidé co měli pump v A")
///  - TokenBOutcome — V4 outcome tokenB
///
/// Use cases:
/// - Token X má 50% overlap s token Y (winner) → X je potential community follow-up
/// - Cluster: tokeny ze stejné community (high mutual similarity)
/// - Rug ring: tokeny s overlapping buyers + same dev = coordinated launches
/// </summary>
public sealed class TokenSimilarityEdgeEntity
{
    public long Id { get; set; }

    /// <summary>Token A mint (lexikograficky &lt; Token B).</summary>
    public string TokenA { get; set; } = "";

    /// <summary>Token B mint.</summary>
    public string TokenB { get; set; } = "";

    /// <summary>Kolik distinct walletů kupilo oba tokeny.</summary>
    public int SharedBuyersCount { get; set; }

    /// <summary>Total distinct buyers tokenA + tokenB - shared (union size).</summary>
    public int UnionBuyersCount { get; set; }

    /// <summary>Jaccard similarity = shared / union (0.0-1.0).</summary>
    public decimal JaccardSimilarity { get; set; }

    /// <summary>V4 outcome tokenA: 0=Unknown, 1=Pump, 2=Neutral, 3=Dump.</summary>
    public int TokenAOutcome { get; set; }

    /// <summary>V4 outcome tokenB.</summary>
    public int TokenBOutcome { get; set; }

    public DateTime LastUpdatedAtUtc { get; set; }
}
