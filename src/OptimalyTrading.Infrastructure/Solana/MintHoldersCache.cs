using System.Collections.Concurrent;
using OptimalyTrading.Application.Interfaces;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// In-memory implementace IMintHoldersCache.
/// TTL 60s — holders se mění rychle, ale 60s consistency mezi paralel workers
/// stačí na úsporu duplicitních RPC při peakech.
/// </summary>
public sealed class MintHoldersCache : IMintHoldersCache
{
    // 5 min TTL — pro free tier optimalizace. Holders se sice mění s každým buy,
    // ale 5min cache pro paralelni workers + retry savings = velky efekt na Helius limit.
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(5);
    private const int MaxEntries = 5_000;

    private readonly ConcurrentDictionary<string, MintHoldersCacheEntry> _cache = new();
    private readonly ConcurrentQueue<string> _order = new();
    private int _hits;
    private int _misses;

    public int Hits => Volatile.Read(ref _hits);
    public int Misses => Volatile.Read(ref _misses);
    public int CurrentSize => _cache.Count;
    public double HitRatePct => (Hits + Misses) == 0 ? 0 : 100.0 * Hits / (Hits + Misses);

    public void RecordHit() => Interlocked.Increment(ref _hits);
    public void RecordMiss() => Interlocked.Increment(ref _misses);

    public MintHoldersCacheEntry? TryGet(string mint)
    {
        if (!_cache.TryGetValue(mint, out var entry)) return null;
        if (DateTime.UtcNow - entry.CachedAtUtc > Ttl)
        {
            _cache.TryRemove(mint, out _);
            return null;
        }
        return entry;
    }

    public void Set(string mint, MintHoldersCacheEntry entry)
    {
        _cache[mint] = entry;
        _order.Enqueue(mint);
        Evict();
    }

    private void Evict()
    {
        while (_cache.Count > MaxEntries && _order.TryDequeue(out var oldest))
        {
            _cache.TryRemove(oldest, out _);
        }
    }
}
