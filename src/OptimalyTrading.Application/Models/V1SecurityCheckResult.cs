using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Models;

public sealed class V1SecurityCheckResult
{
    public required string Mint { get; init; }
    public required string BondingCurveKey { get; init; }
    public bool MintAuthorityDisabled { get; init; }
    public bool FreezeAuthorityDisabled { get; init; }
    public bool BondingCurveOk { get; init; }
    public bool IsToken2022 { get; init; }
    public V1FailReason FailReasons { get; init; } = V1FailReason.None;
    public string? Notes { get; init; }
    public int DurationMs { get; init; }
    public DateTime CheckedAtUtc { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Token-2022 sam o sobe NENI FAIL — Pump.fun ho pouziva by-default.
    /// Hard FAIL je jen pokud ma TransferHookActive extension (zakaze prodeje).
    /// Token2022Detected zustava jako informativni flag (UI ikona warning).
    /// </summary>
    public bool PassedV1 =>
        MintAuthorityDisabled &&
        FreezeAuthorityDisabled &&
        BondingCurveOk &&
        (FailReasons & ~V1FailReason.Token2022Detected) == V1FailReason.None;
}
