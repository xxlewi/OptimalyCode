namespace OptimalyTrading.Domain.Entities;

public sealed class ScoreSnapshotEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required Guid TokenId { get; set; }
    public DateTimeOffset CapturedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public int AgeSeconds { get; set; }
    /// <summary>Final weighted score 0-15.</summary>
    public double Score { get; set; }
    public int DevWalletScore { get; set; }
    public int HolderScore { get; set; }
    public int VelocityScore { get; set; }
    public int SmartMoneyScore { get; set; }
    public int SocialScore { get; set; }
    public double NarrativeMultiplier { get; set; }
}
