using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

public class MintHoldersCacheTests
{
    [Fact]
    public void Set_TryGet_Hit()
    {
        var cache = new MintHoldersCache();
        var entry = new MintHoldersCacheEntry(50m, 5m, 60m, 30m, 12, DateTime.UtcNow);
        cache.Set("mint1", entry);

        var got = cache.TryGet("mint1");

        Assert.NotNull(got);
        Assert.Equal(50m, got.Top10ConcentrationPct);
        Assert.Equal(12, got.HoldersTopN);
    }

    [Fact]
    public void TryGet_NotInCache_ReturnsNull()
    {
        var cache = new MintHoldersCache();
        Assert.Null(cache.TryGet("nonexistent"));
    }

    [Fact]
    public void TryGet_AfterTtl_ReturnsNull()
    {
        var cache = new MintHoldersCache();
        // 6 minut stara — nad TTL 5 min (Sprint 3.8 free tier optimization)
        var stale = new MintHoldersCacheEntry(50m, 5m, 60m, 30m, 12, DateTime.UtcNow.AddMinutes(-6));
        cache.Set("stale", stale);
        Assert.Null(cache.TryGet("stale"));
    }

    [Fact]
    public void TryGet_FreshEntry_StillHit()
    {
        var cache = new MintHoldersCache();
        // 4 min stará = stále fresh (TTL 5 min)
        var fresh = new MintHoldersCacheEntry(50m, 5m, 60m, 30m, 12, DateTime.UtcNow.AddMinutes(-4));
        cache.Set("fresh", fresh);
        Assert.NotNull(cache.TryGet("fresh"));
    }

    [Fact]
    public void HitMissCounters_Track()
    {
        var cache = new MintHoldersCache();
        cache.RecordMiss();
        cache.RecordMiss();
        cache.RecordHit();
        Assert.Equal(1, cache.Hits);
        Assert.Equal(2, cache.Misses);
        Assert.Equal(33.33, Math.Round(cache.HitRatePct, 2));
    }
}
