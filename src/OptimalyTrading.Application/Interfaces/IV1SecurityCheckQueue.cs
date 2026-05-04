namespace OptimalyTrading.Application.Interfaces;

/// <summary>Producent enqueue rozhraní pro V1 security check worker.</summary>
public interface IV1SecurityCheckQueue
{
    void Enqueue(V1CheckRequest request);

    int PendingCount { get; }
}

public sealed record V1CheckRequest(string Mint, string BondingCurveKey);
