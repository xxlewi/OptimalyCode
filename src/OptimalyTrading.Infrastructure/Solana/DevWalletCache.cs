using System.Collections.Concurrent;
using OptimalyTrading.Application.Interfaces;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// In-memory implementace IDevWalletCache.
/// Pump.fun developer může vytvořit 5 tokenů za hodinu — stejný wallet → stejný RPC výsledek.
/// TTL 30 min = neurážíme RPC opakovanými dotazy ale data jsou stále čerstvá pro V2 score.
/// </summary>
public sealed class DevWalletCache : IDevWalletCache
{
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(30);
    private const int MaxEntries = 5_000;

    private readonly ConcurrentDictionary<string, DevWalletCacheEntry> _cache = new();
    private readonly ConcurrentQueue<string> _order = new();
    private int _hits;
    private int _misses;

    public int Hits => Volatile.Read(ref _hits);
    public int Misses => Volatile.Read(ref _misses);
    public int CurrentSize => _cache.Count;
    public double HitRatePct => (Hits + Misses) == 0 ? 0 : 100.0 * Hits / (Hits + Misses);

    public void RecordHit() => Interlocked.Increment(ref _hits);
    public void RecordMiss() => Interlocked.Increment(ref _misses);

    public DevWalletCacheEntry? TryGet(string wallet)
    {
        if (!_cache.TryGetValue(wallet, out var entry)) return null;
        if (DateTime.UtcNow - entry.CachedAtUtc > Ttl)
        {
            _cache.TryRemove(wallet, out _);
            return null;
        }
        return entry;
    }

    public Task<DevWalletCacheEntry?> TryGetAsync(string wallet, CancellationToken ct = default) =>
        Task.FromResult(TryGet(wallet));

    public void Set(string wallet, DevWalletCacheEntry entry)
    {
        _cache[wallet] = entry;
        _order.Enqueue(wallet);
        Evict();
    }

    public Task SetAsync(string wallet, DevWalletCacheEntry entry, CancellationToken ct = default)
    {
        Set(wallet, entry);
        return Task.CompletedTask;
    }

    private void Evict()
    {
        while (_cache.Count > MaxEntries && _order.TryDequeue(out var oldest))
        {
            _cache.TryRemove(oldest, out _);
        }
    }
}
