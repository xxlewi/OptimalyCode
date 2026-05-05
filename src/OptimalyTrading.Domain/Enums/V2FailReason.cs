namespace OptimalyTrading.Domain.Enums;

/// <summary>
/// Důvody proč V2 dev wallet check selhal (RPC issues nebo penalty kategorie).
/// Flags = může být víc důvodů zároveň.
/// </summary>
[Flags]
public enum V2FailReason
{
    None = 0,

    /// <summary>RPC getSignaturesForAddress nedostupné.</summary>
    SignaturesRpcUnavailable = 1 << 0,

    /// <summary>RPC getBalance nedostupné.</summary>
    BalanceRpcUnavailable = 1 << 1,

    /// <summary>Serial creator: > 50 tokenů v lifetime (-5).</summary>
    SerialCreatorExtreme = 1 << 2,

    /// <summary>Serial creator: > 20 tokenů v lifetime (-3).</summary>
    SerialCreatorHigh = 1 << 3,

    /// <summary>Burst pattern: > 5 tokenů za 24h (-3).</summary>
    BurstCreatorExtreme = 1 << 4,

    /// <summary>Burst pattern: > 2 tokeny za 24h (-1).</summary>
    BurstCreatorMild = 1 << 5,

    /// <summary>Wallet age < 1 den (-3).</summary>
    BrandNewWallet = 1 << 6,

    /// <summary>Wallet age < 7 dní (-1).</summary>
    YoungWallet = 1 << 7,

    /// <summary>SOL balance < 0.1 (drained, -1).</summary>
    DrainedWallet = 1 << 8,

    /// <summary>Exception během RPC volání.</summary>
    Exception = 1 << 9,

    /// <summary>Wallet má >= 1000 lifetime tx — sigs jsou jen poslední 1000, age může být podceněná.</summary>
    WalletDataIncomplete = 1 << 10,

    /// <summary>Dev má 5+ past tokens s avg peak &lt; 1.5× — proven serial dumper (-3).</summary>
    PoorDevHistory = 1 << 11,

    /// <summary>Dev má 3+ past tokens s avg peak ≥ 5× — verified successful dev (+2).</summary>
    SuccessfulDevHistory = 1 << 12
}
