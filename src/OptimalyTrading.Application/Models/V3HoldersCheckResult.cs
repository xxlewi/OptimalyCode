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
}
