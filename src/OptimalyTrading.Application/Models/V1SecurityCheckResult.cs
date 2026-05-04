namespace OptimalyTrading.Application.Models;

public sealed class V1SecurityCheckResult
{
    public required string Mint { get; init; }
    public required string BondingCurveKey { get; init; }
    public bool MintAuthorityDisabled { get; init; }
    public bool FreezeAuthorityDisabled { get; init; }
    public bool BondingCurveOk { get; init; }
    public string? Notes { get; init; }
    public int DurationMs { get; init; }
    public DateTime CheckedAtUtc { get; init; } = DateTime.UtcNow;

    public bool PassedV1 => MintAuthorityDisabled && FreezeAuthorityDisabled && BondingCurveOk;
}
