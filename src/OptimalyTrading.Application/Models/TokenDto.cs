using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Models;

public sealed record TokenDto
{
    public required Guid Id { get; init; }
    public required string Address { get; init; }
    public required string Ticker { get; init; }
    public required string Name { get; init; }
    public string? ImageUrl { get; init; }
    public required string CreatorWallet { get; init; }
    public required DateTimeOffset CreatedAtUtc { get; init; }
    public TimeSpan Age => DateTimeOffset.UtcNow - CreatedAtUtc;

    public required PipelineStage Stage { get; init; }
    public required DecisionAction Action { get; init; }
    public RejectReason RejectReason { get; init; }
    public Narrative Narrative { get; init; }

    public int? CurrentScore { get; init; }
    public ScoreTrend Trend { get; init; }

    public int SafetyScore { get; init; }
    public int DevWalletScore { get; init; }
    public int HolderScore { get; init; }
    public int VelocityScore { get; init; }
    public int SmartMoneyScore { get; init; }
    public int SocialScore { get; init; }
    public double NarrativeMultiplier { get; init; } = 1.0;

    public int Subtotal => DevWalletScore + HolderScore + VelocityScore + SmartMoneyScore + SocialScore;

    public string ShortAddress => Address.Length > 14
        ? $"{Address[..6]}...{Address[^4..]}"
        : Address;

    public string ShortCreator => CreatorWallet.Length > 14
        ? $"{CreatorWallet[..6]}...{CreatorWallet[^4..]}"
        : CreatorWallet;

    public string AgeDisplay
    {
        get
        {
            var age = Age;
            if (age.TotalSeconds < 60) return $"{(int)age.TotalSeconds}s";
            if (age.TotalMinutes < 60) return $"{(int)age.TotalMinutes}:{age.Seconds:D2}";
            return $"{(int)age.TotalHours}h {age.Minutes}m";
        }
    }
}
