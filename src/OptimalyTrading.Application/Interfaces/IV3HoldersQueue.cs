namespace OptimalyTrading.Application.Interfaces;

public interface IV3HoldersQueue
{
    void Enqueue(V3CheckRequest request);

    int PendingCount { get; }

    int OverflowCount { get; }

    int DroppedDuplicates { get; }
}

public sealed record V3CheckRequest(string Mint, string DevWallet, string BondingCurveKey);
