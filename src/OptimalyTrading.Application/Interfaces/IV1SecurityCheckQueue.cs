namespace OptimalyTrading.Application.Interfaces;

/// <summary>Producent enqueue rozhraní pro V1 security check worker.</summary>
public interface IV1SecurityCheckQueue
{
    void Enqueue(V1CheckRequest request);

    int PendingCount { get; }

    /// <summary>Kolikrát writer narazil na full channel (writer nemohl předat data).</summary>
    int OverflowCount { get; }

    /// <summary>Kolikrát byl mint odmítnutý kvůli LRU dedup (duplikát).</summary>
    int DroppedDuplicates { get; }
}

public sealed record V1CheckRequest(string Mint, string BondingCurveKey, string DevWallet);
