namespace OptimalyTrading.Domain.Enums;

/// <summary>
/// Důvody proč V3 holders check má score penalty (RPC issues + risk patterns).
/// Flags = může být víc důvodů zároveň.
/// </summary>
[Flags]
public enum V3FailReason
{
    None = 0,

    /// <summary>RPC getTokenLargestAccounts nedostupné.</summary>
    HoldersRpcUnavailable = 1 << 0,

    /// <summary>RPC getTokenSupply nedostupné.</summary>
    SupplyRpcUnavailable = 1 << 1,

    /// <summary>Top 10 holders > 70% supply (-3, extreme whale concentration).</summary>
    Top10ConcentrationExtreme = 1 << 2,

    /// <summary>Top 10 holders > 50% supply (-2).</summary>
    Top10ConcentrationHigh = 1 << 3,

    /// <summary>Top 10 holders > 30% supply (-1).</summary>
    Top10ConcentrationMedium = 1 << 4,

    /// <summary>Dev wallet drží > 20% supply (-3, dump risk).</summary>
    DevHoldingHigh = 1 << 5,

    /// <summary>Dev wallet drží > 10% supply (-1).</summary>
    DevHoldingMedium = 1 << 6,

    /// <summary>Bonding curve drží > 80% supply (-2, žádný organic interest).</summary>
    BondingCurveStuck = 1 << 7,

    /// <summary>Single non-dev/non-bc whale > 30% (-2, single dump leverage).</summary>
    SingleWhaleDetected = 1 << 8,

    /// <summary>Exception během RPC volání.</summary>
    Exception = 1 << 9,

    /// <summary>Top 20 holders ≥3 z nich jsou funded ze stejné funder wallet — sneaky preload pattern (-5).</summary>
    RugRingFunderPattern = 1 << 10
}
