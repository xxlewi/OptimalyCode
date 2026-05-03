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
    Other
}
