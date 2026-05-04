namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Aggregator pro získání kompletního score sheet (V1 + V2 + V3) pro daný mint.
/// Používá se v Phase 7 buy decision a v UI pro per-token detail view.
/// </summary>
public interface ITokenScoreAggregator
{
    Task<TokenScoreSheet?> GetScoreSheetAsync(string mint, CancellationToken ct = default);
}

/// <summary>
/// Snapshot kombinovaného hodnocení tokenu — pokud nějaký check ještě nebyl proveden,
/// pole je null. Ne null neznamená "checks neexistují", ale "není pro tento mint záznam".
/// </summary>
public sealed record TokenScoreSheet(
    string Mint,
    string? DevWallet,
    bool? V1Passed,
    int? V1FailReasons,
    int? V2Score,
    int? V2FailReasons,
    int? V3Score,
    int? V3FailReasons,
    DateTime? V1CheckedAtUtc,
    DateTime? V2CheckedAtUtc,
    DateTime? V3CheckedAtUtc);
