using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Models;

public sealed record DecisionRecordDto
{
    public required Guid Id { get; init; }
    public required string Ticker { get; init; }
    public required string Address { get; init; }
    public required string CreatorWallet { get; init; }
    public required Narrative Narrative { get; init; }

    public required DateTimeOffset DetectedAtUtc { get; init; }
    public required DateTimeOffset DecisionAtUtc { get; init; }

    // Score snapshot v moment rozhodnutí
    public int DevWalletScore { get; init; }
    public int HolderScore { get; init; }
    public int VelocityScore { get; init; }
    public int SmartMoneyScore { get; init; }
    public int SocialScore { get; init; }
    public double NarrativeMultiplier { get; init; }
    public double FinalScore { get; init; }

    // Co jsme udělali
    public required DecisionAction OurDecision { get; init; }
    public RejectReason RejectReason { get; init; }
    public decimal? OurInvestedUsd { get; init; }
    public decimal? OurPnlUsd { get; init; }
    public decimal? OurExitMultiplier { get; init; }

    // Skutečnost — peak multi reached post-decision
    public required decimal PeakMultiplier { get; init; }
    public DateTimeOffset? PeakAtUtc { get; init; }

    // Rating správnosti rozhodnutí
    public required DecisionRating Rating { get; init; }

    public string ShortAddress => Address.Length > 14 ? $"{Address[..6]}...{Address[^4..]}" : Address;
    public string ShortCreator => CreatorWallet.Length > 14 ? $"{CreatorWallet[..6]}...{CreatorWallet[^4..]}" : CreatorWallet;

    public TimeSpan TimeToDecide => DecisionAtUtc - DetectedAtUtc;
}
