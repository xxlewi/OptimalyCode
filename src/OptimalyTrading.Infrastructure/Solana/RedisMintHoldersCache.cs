using System.Text.Json;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using StackExchange.Redis;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Redis-backed implementace IMintHoldersCache. Persistentní mezi restarty.
/// Klíče: "v3:mh:{mint}", TTL 60s přes Redis EXPIRE.
/// Hit/Miss counters lokálně (per-instance metric, Redis aggregation by byl overkill).
/// </summary>
public sealed class RedisMintHoldersCache : IMintHoldersCache
{
    private const string KeyPrefix = "v3:mh:";
    private static readonly TimeSpan Ttl = TimeSpan.FromSeconds(60);

    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisMintHoldersCache> _logger;
    private int _hits;
    private int _misses;

    public RedisMintHoldersCache(IConnectionMultiplexer redis, ILogger<RedisMintHoldersCache> logger)
    {
        _redis = redis;
        _logger = logger;
    }

    public int Hits => Volatile.Read(ref _hits);
    public int Misses => Volatile.Read(ref _misses);
    public int CurrentSize => 0; // Redis DBSIZE per-prefix scan je drahý — neprovádíme.
    public double HitRatePct => (Hits + Misses) == 0 ? 0 : 100.0 * Hits / (Hits + Misses);

    public void RecordHit() => Interlocked.Increment(ref _hits);
    public void RecordMiss() => Interlocked.Increment(ref _misses);

    public MintHoldersCacheEntry? TryGet(string mint)
    {
        try
        {
            var db = _redis.GetDatabase();
            var raw = db.StringGet(KeyPrefix + mint);
            if (raw.IsNullOrEmpty) return null;
            return JsonSerializer.Deserialize<MintHoldersCacheEntry>((string)raw!);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache GET failed for mint {Mint} — fallback to miss", mint);
            return null;
        }
    }

    public void Set(string mint, MintHoldersCacheEntry entry)
    {
        try
        {
            var db = _redis.GetDatabase();
            var json = JsonSerializer.Serialize(entry);
            db.StringSet(KeyPrefix + mint, json, Ttl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache SET failed for mint {Mint}", mint);
        }
    }
}
