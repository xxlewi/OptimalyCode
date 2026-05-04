namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Cache pro V2 dev wallet RPC výsledky. In-memory nebo Redis (production).
/// TTL 30 min — dev wallet stats se rychle nemění.
/// </summary>
public interface IDevWalletCache
{
    DevWalletCacheEntry? TryGet(string wallet);
    Task<DevWalletCacheEntry?> TryGetAsync(string wallet, CancellationToken ct = default);

    void Set(string wallet, DevWalletCacheEntry entry);
    Task SetAsync(string wallet, DevWalletCacheEntry entry, CancellationToken ct = default);

    int Hits { get; }
    int Misses { get; }
    int CurrentSize { get; }
    double HitRatePct { get; }

    void RecordHit();
    void RecordMiss();
}

public sealed record DevWalletCacheEntry(int TotalTxCount, int WalletAgeDays, decimal SolBalance, DateTime CachedAtUtc);
