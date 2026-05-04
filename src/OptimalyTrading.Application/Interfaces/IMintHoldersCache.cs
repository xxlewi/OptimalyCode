namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Cache pro V3 holders RPC výsledky per-mint. Pro continuous monitoring (Phase 4 territory)
/// je důležité aby paralel workers nedělali duplicitní RPC calls.
/// TTL 60s = holders se mění s každým buy, ale 60s consistency je akceptovatelná.
/// </summary>
public interface IMintHoldersCache
{
    MintHoldersCacheEntry? TryGet(string mint);
    void Set(string mint, MintHoldersCacheEntry entry);

    int Hits { get; }
    int Misses { get; }
    int CurrentSize { get; }
    double HitRatePct { get; }

    void RecordHit();
    void RecordMiss();
}

public sealed record MintHoldersCacheEntry(
    decimal Top10ConcentrationPct,
    decimal DevHoldingPct,
    decimal BondingCurvePct,
    decimal TopHolderPct,
    int HoldersTopN,
    DateTime CachedAtUtc);
