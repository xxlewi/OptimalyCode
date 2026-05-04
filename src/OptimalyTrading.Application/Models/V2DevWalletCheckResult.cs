using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Models;

public sealed class V2DevWalletCheckResult
{
    public required string Mint { get; init; }
    public required string DevWallet { get; init; }
    public int TotalTokensCount { get; init; }
    public int RecentTokensCount { get; init; }
    public int WalletAgeDays { get; init; }
    public decimal SolBalance { get; init; }
    public int Score { get; init; }
    public V2FailReason FailReasons { get; init; } = V2FailReason.None;
    public string? Notes { get; init; }
    public int DurationMs { get; init; }
    public DateTime CheckedAtUtc { get; init; } = DateTime.UtcNow;
}
