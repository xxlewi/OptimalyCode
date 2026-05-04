namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Aggregator pro získání kompletního score sheet (V1 + V2 + V3) pro daný mint.
/// Používá se v Phase 7 buy decision a v UI pro per-token detail view.
///
/// PERFORMANCE: GetScoreSheetAsync dělá 3 sequential DB queries (1 per phase, OrderByDescending).
/// Pro **batch** scenario (Phase 7 monitoring 100+ mints) preferuj:
///   - GetScoreSheetsBatchAsync(mints) — single query s LATERAL JOIN nebo CTE per phase
///   - Nebo per-mint cache (Redis hash "ts:{mint}" s TTL 30s)
/// Pro single-shot Phase 7 buy decision je 3 query OK (~5-15ms aggregate).
/// </summary>
public interface ITokenScoreAggregator
{
    Task<TokenScoreSheet?> GetScoreSheetAsync(string mint, CancellationToken ct = default);

    /// <summary>
    /// Batch verze — efektivnější pro Phase 7 monitoring více mintů najednou.
    /// Implementace: 3 single queries (V1/V2/V3) s WHERE Mint IN (...) + GROUP BY (latest per mint).
    /// Vrátí jen mints které mají alespoň 1 záznam v některé phase.
    /// </summary>
    Task<IReadOnlyDictionary<string, TokenScoreSheet>> GetScoreSheetsBatchAsync(IReadOnlyList<string> mints, CancellationToken ct = default);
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
