using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.Entities;

public sealed class TokenEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public required string Address { get; set; }
    public required string Ticker { get; set; }
    public required string Name { get; set; }
    public string? ImageUrl { get; set; }
    public required string CreatorWallet { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

    public PipelineStage Stage { get; set; } = PipelineStage.Firehose;
    public DecisionAction Action { get; set; } = DecisionAction.Pending;
    public RejectReason RejectReason { get; set; } = RejectReason.None;
    public Narrative Narrative { get; set; } = Narrative.Unknown;

    public int? CurrentScore { get; set; }
    public ScoreTrend Trend { get; set; } = ScoreTrend.Unknown;

    public int SafetyScore { get; set; }
    public int DevWalletScore { get; set; }
    public int HolderScore { get; set; }
    public int VelocityScore { get; set; }
    public int SmartMoneyScore { get; set; }
    public int SocialScore { get; set; }
    public double NarrativeMultiplier { get; set; } = 1.0;
}
