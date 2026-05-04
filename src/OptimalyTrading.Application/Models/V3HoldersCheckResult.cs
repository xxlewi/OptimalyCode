using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Models;

public sealed class V3HoldersCheckResult
{
    public required string Mint { get; init; }
    public required string DevWallet { get; init; }
    public decimal Top10ConcentrationPct { get; init; }
    public decimal DevHoldingPct { get; init; }
    public decimal BondingCurvePct { get; init; }
    public decimal TopHolderPct { get; init; }
    public int HoldersTopN { get; init; }
    public int Score { get; init; }
    public V3FailReason FailReasons { get; init; } = V3FailReason.None;
    public string? Notes { get; init; }
    public int DurationMs { get; init; }
    public DateTime CheckedAtUtc { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Top 20 holders s identity tagy (z WalletNetworkBuilder lookup).
    /// Worker je persist do token_holder_snapshots pro pozdější network analysis.
    /// </summary>
    public IReadOnlyList<HolderSnapshotItem> TopHolders { get; init; } = Array.Empty<HolderSnapshotItem>();

    // Network identity counts — pro UI a debug.
    public int SmartMoneyHoldersCount { get; init; }
    public int WhaleHoldersCount { get; init; }
    public int SniperHoldersCount { get; init; }
    public int DeveloperSubWalletsCount { get; init; }
}

public sealed record HolderSnapshotItem(
    int Rank,
    string TokenAccountAddress,
    string OwnerAddress,
    decimal UiAmount,
    decimal PercentOfSupply,
    SmartWalletCategory Category,
    bool IsDeveloperWallet,
    bool IsBondingCurve);
