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

    /// <summary>Final weighted score 0-15 (subtotal × narrative multiplier).</summary>
    public double? CurrentScore { get; set; }
    public ScoreTrend Trend { get; set; } = ScoreTrend.Unknown;

    /// <summary>V2 Dev wallet — 0-10, váha 25%.</summary>
    public int DevWalletScore { get; set; }

    /// <summary>V3 Holders — 0-10, váha 25%.</summary>
    public int HolderScore { get; set; }

    /// <summary>V4 Velocity — 0-10, váha 20%.</summary>
    public int VelocityScore { get; set; }

    /// <summary>V5 Smart money — 0-10, váha 20%.</summary>
    public int SmartMoneyScore { get; set; }

    /// <summary>V6 Social — 0-10, váha 10%.</summary>
    public int SocialScore { get; set; }

    /// <summary>Narrative multiplier 0.7-1.5.</summary>
    public double NarrativeMultiplier { get; set; } = 1.0;
}
