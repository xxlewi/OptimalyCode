namespace OptimalyTrading.Application.Models;

public sealed record ScoreSnapshotDto
{
    public required DateTimeOffset CapturedAtUtc { get; init; }
    public required int AgeSeconds { get; init; }
    /// <summary>Final weighted score 0-15.</summary>
    public required double Score { get; init; }
    public int DevWalletScore { get; init; }
    public int HolderScore { get; init; }
    public int VelocityScore { get; init; }
    public int SmartMoneyScore { get; init; }
    public int SocialScore { get; init; }
    public double NarrativeMultiplier { get; init; } = 1.0;
}
