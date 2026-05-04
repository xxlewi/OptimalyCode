namespace OptimalyTrading.Application.Interfaces;

public interface IV2DevWalletQueue
{
    void Enqueue(V2CheckRequest request);

    int PendingCount { get; }

    int OverflowCount { get; }

    int DroppedDuplicates { get; }
}

/// <summary>
/// V2 check request. BondingCurveKey se propaguje z PumpPortal create eventu pro
/// pripadny V2→V3 chain (V3 holders potrebuje BC PDA pro bondingCurvePct calculation).
/// </summary>
public sealed record V2CheckRequest(string Mint, string DevWallet, string BondingCurveKey = "");
