using System.Text.Json;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using StackExchange.Redis;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Redis-backed implementace IDevWalletCache. Persistentní mezi restarty aplikace.
/// Klíče: "v2:dw:{wallet}", TTL 30 min přes Redis EXPIRE.
/// Hit/Miss counters lokálně (Redis INCR by byl overkill pro display-only metrics).
/// </summary>
public sealed class RedisDevWalletCache : IDevWalletCache
{
    private const string KeyPrefix = "v2:dw:";
    private static readonly TimeSpan Ttl = TimeSpan.FromMinutes(30);

    private readonly IConnectionMultiplexer _redis;
    private readonly ILogger<RedisDevWalletCache> _logger;
    private int _hits;
    private int _misses;

    public RedisDevWalletCache(IConnectionMultiplexer redis, ILogger<RedisDevWalletCache> logger)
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

    public DevWalletCacheEntry? TryGet(string wallet) => TryGetAsync(wallet).GetAwaiter().GetResult();

    public async Task<DevWalletCacheEntry?> TryGetAsync(string wallet, CancellationToken ct = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var raw = await db.StringGetAsync(KeyPrefix + wallet);
            if (raw.IsNullOrEmpty) return null;
            return JsonSerializer.Deserialize<DevWalletCacheEntry>((string)raw!);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache GET failed for wallet {Wallet} — fallback to miss", wallet);
            return null;
        }
    }

    public void Set(string wallet, DevWalletCacheEntry entry) => SetAsync(wallet, entry).GetAwaiter().GetResult();

    public async Task SetAsync(string wallet, DevWalletCacheEntry entry, CancellationToken ct = default)
    {
        try
        {
            var db = _redis.GetDatabase();
            var json = JsonSerializer.Serialize(entry);
            await db.StringSetAsync(KeyPrefix + wallet, json, Ttl);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Redis cache SET failed for wallet {Wallet}", wallet);
        }
    }
}
