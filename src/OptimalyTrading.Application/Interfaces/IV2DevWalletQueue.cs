namespace OptimalyTrading.Application.Interfaces;

public interface IV2DevWalletQueue
{
    void Enqueue(V2CheckRequest request);

    int PendingCount { get; }

    int OverflowCount { get; }

    int DroppedDuplicates { get; }
}

public sealed record V2CheckRequest(string Mint, string DevWallet);
