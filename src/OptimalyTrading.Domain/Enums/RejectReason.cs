namespace OptimalyTrading.Domain.Enums;

public enum RejectReason
{
    None,
    MintAuthorityNotRevoked,
    FreezeAuthorityNotRevoked,
    Honeypot,
    UnlockedLiquidity,
    SerialRugger,
    DevDumping,
    BundlingDetected,
    SingleFunderConcentration,
    SybilPattern,
    LowQualitySignals,
    StagnantLiquidity,
    /// <summary>RPC node nevrátil mint nebo bonding curve data.</summary>
    RpcUnavailable,
    /// <summary>Mint nebo BC layout neočekávaný — cizí program nebo nový schema.</summary>
    InvalidLayout,
    /// <summary>V1 queue overflow → check zahozen.</summary>
    QueueOverflow,
    Other
}
