using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Models;

/// <summary>
/// Komplet detail tokenu — agregát pro Token detail stránku.
/// Drag z DB jednou per request: TokenProfile + V1-V6 latest checks + V4 history + decision + position + narrative state.
/// </summary>
public sealed record TokenDetailsDto
{
    public required TokenDto Token { get; init; }

    /// <summary>Score evolution z V4 checks (last 200, chronologically).</summary>
    public IReadOnlyList<ScoreSnapshotDto> ScoreHistory { get; init; } = Array.Empty<ScoreSnapshotDto>();

    /// <summary>Events timeline: create, V1 check, V4 checks, decision.</summary>
    public IReadOnlyList<PipelineEventDto> Events { get; init; } = Array.Empty<PipelineEventDto>();

    /// <summary>Decision log entry pokud token přešel do Signal/Watch.</summary>
    public DecisionRecordDto? Decision { get; init; }

    // === Latest layer checks (raw entity z DB pro UI rendering) ===

    public V1SecurityCheckEntity? V1 { get; init; }
    public V2DevWalletCheckEntity? V2 { get; init; }
    public V3HoldersCheckEntity? V3 { get; init; }
    public V4VelocityCheckEntity? V4 { get; init; }
    public V5SmartMoneyCheckEntity? V5 { get; init; }
    public V6SocialCheckEntity? V6 { get; init; }

    /// <summary>V7 narrative state pro klasifikovanou kategorii (None pokud Narrative.None).</summary>
    public NarrativeStateEntity? NarrativeState { get; init; }

    /// <summary>Pokud token má aktivní/uzavřenou DryRun pozici.</summary>
    public PositionEntity? Position { get; init; }

    /// <summary>V4 outcome aggregates: kolik checků bylo Pump (1) vs Dump (3) za 24h.</summary>
    public int V4PumpOutcomes { get; init; }
    public int V4DumpOutcomes { get; init; }

    /// <summary>Network signals z TokenProfile.</summary>
    public int ClusterMembersBought { get; init; }
    public int SimilarTokensCount { get; init; }
    public int SimilarPumpedTokensCount { get; init; }

    /// <summary>Top buyers tokenu (last 5 min, by SOL volume) s identitou + performance.</summary>
    public IReadOnlyList<TokenBuyerInfo> TopBuyers { get; init; } = Array.Empty<TokenBuyerInfo>();

    /// <summary>Top holders z V3 latest snapshot (top 20 by % supply).</summary>
    public IReadOnlyList<TokenHolderInfo> TopHolders { get; init; } = Array.Empty<TokenHolderInfo>();
}

/// <summary>Top buyer pro Token detail "rozkrývání sítě" — kdo kupuje + jaký má profil.</summary>
public sealed record TokenBuyerInfo
{
    public required string Address { get; init; }
    public decimal TotalSolBought { get; init; }
    public int TradeCount { get; init; }
    public DateTime FirstBuyAtUtc { get; init; }
    /// <summary>SmartWalletCategory enum int (0=Unknown).</summary>
    public int Category { get; init; }
    public int PerformanceScore { get; init; }
    public decimal WinRate { get; init; }
    /// <summary>WalletReputation enum int (0=Unknown, 1=Trusted, 2=Risky, 3=Blacklisted).</summary>
    public int Reputation { get; init; }
}

/// <summary>Top holder pro Token detail — z latest TokenHolderSnapshot.</summary>
public sealed record TokenHolderInfo
{
    public required int Rank { get; init; }
    public required string OwnerAddress { get; init; }
    public decimal UiAmount { get; init; }
    public decimal PercentOfSupply { get; init; }
    public int HolderCategory { get; init; }
    public bool IsDeveloper { get; init; }
    public bool IsBondingCurve { get; init; }
    /// <summary>Kategorie z SmartWalletEntity pokud je v naší DB (0=Unknown).</summary>
    public int SmartCategory { get; init; }
}
