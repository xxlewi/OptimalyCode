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

    /// <summary>Final weighted score 0-15.</summary>
    public double? CurrentScore { get; init; }
    public ScoreTrend Trend { get; init; }

    /// <summary>0-10, váha 25%.</summary>
    public int DevWalletScore { get; init; }
    /// <summary>0-10, váha 25%.</summary>
    public int HolderScore { get; init; }
    /// <summary>0-10, váha 20%.</summary>
    public int VelocityScore { get; init; }
    /// <summary>0-10, váha 20%.</summary>
    public int SmartMoneyScore { get; init; }
    /// <summary>0-10, váha 10%.</summary>
    public int SocialScore { get; init; }
    public double NarrativeMultiplier { get; init; } = 1.0;

    /// <summary>Vážený součet vrstev 0-10 (bez narrative multiplier).</summary>
    public double Subtotal =>
        0.25 * DevWalletScore +
        0.25 * HolderScore +
        0.20 * VelocityScore +
        0.20 * SmartMoneyScore +
        0.10 * SocialScore;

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
