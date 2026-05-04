using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

/// <summary>
/// Unit tests pro in-memory DevWalletCache: TTL expiry, LRU eviction, hit/miss counters.
/// </summary>
public class DevWalletCacheTests
{
    [Fact]
    public void Set_Then_TryGet_Hit()
    {
        var cache = new DevWalletCache();
        var entry = new DevWalletCacheEntry(5, 90, 2.5m, DateTime.UtcNow);
        cache.Set("walletA", entry);

        var got = cache.TryGet("walletA");

        Assert.NotNull(got);
        Assert.Equal(5, got.TotalTxCount);
        Assert.Equal(90, got.WalletAgeDays);
        Assert.Equal(2.5m, got.SolBalance);
    }

    [Fact]
    public void TryGet_NotInCache_ReturnsNull()
    {
        var cache = new DevWalletCache();
        Assert.Null(cache.TryGet("nonexistent"));
    }

    [Fact]
    public void TryGet_AfterTtlExpiry_ReturnsNull()
    {
        var cache = new DevWalletCache();
        // Manualne nastavime entry s starym CachedAtUtc (>30 min stary)
        var staleEntry = new DevWalletCacheEntry(5, 90, 2.5m, DateTime.UtcNow.AddMinutes(-31));
        cache.Set("walletStale", staleEntry);

        var got = cache.TryGet("walletStale");

        Assert.Null(got); // expired entries musi byt evikovany
    }

    [Fact]
    public void TryGet_FreshEntry_StillHit()
    {
        var cache = new DevWalletCache();
        // 29 minut stara = stale fresh (TTL=30 min)
        var entry = new DevWalletCacheEntry(5, 90, 2.5m, DateTime.UtcNow.AddMinutes(-29));
        cache.Set("walletFresh", entry);

        var got = cache.TryGet("walletFresh");

        Assert.NotNull(got);
    }

    [Fact]
    public void LruEviction_OverflowMaxEntries()
    {
        var cache = new DevWalletCache();
        // MaxEntries = 5_000. Pridame 5_001 → nejstarsi musi byt odstranen.
        var entry = new DevWalletCacheEntry(1, 1, 0.1m, DateTime.UtcNow);
        for (var i = 0; i < 5_001; i++)
        {
            cache.Set($"wallet_{i:D5}", entry);
        }

        Assert.True(cache.CurrentSize <= 5_000, $"Cache size {cache.CurrentSize} prekrocila MaxEntries");
        // wallet_00000 (nejstarsi) nesmi existovat
        Assert.Null(cache.TryGet("wallet_00000"));
        // wallet_05000 (nejnovejsi) musi existovat
        Assert.NotNull(cache.TryGet("wallet_05000"));
    }

    [Fact]
    public void HitMissCounters_Track()
    {
        var cache = new DevWalletCache();
        cache.Set("w1", new DevWalletCacheEntry(1, 1, 0.1m, DateTime.UtcNow));

        cache.RecordMiss(); // simulujeme caller flow
        Assert.Equal(0, cache.Hits);
        Assert.Equal(1, cache.Misses);

        var got = cache.TryGet("w1");
        Assert.NotNull(got);
        cache.RecordHit();
        Assert.Equal(1, cache.Hits);
        Assert.Equal(50.0, cache.HitRatePct);
    }

    [Fact]
    public void HitRate_ZeroWhenNoActivity()
    {
        var cache = new DevWalletCache();
        Assert.Equal(0, cache.HitRatePct);
    }
}
