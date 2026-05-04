using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// LRU pool sledovaných mintů pro V4 velocity tracking.
/// Subscribe → přidá do pool + ITokenTradeStream subscribe.
/// Při překroceni MaxCapacity → eviction nejstaršího (auto-unsubscribe).
/// Plus auto-expire po V4TrackingWindowMinutes (default 60 min).
/// </summary>
public sealed class V4SubscriptionManager : IV4SubscriptionManager
{
    private readonly ITokenTradeStream _stream;
    private readonly ILogger<V4SubscriptionManager> _logger;
    private readonly int _maxCapacity;
    private readonly TimeSpan _trackingWindow;

    // Mint → SubscribedAtUtc. ConcurrentDictionary pro O(1) add/remove + thread-safety.
    private readonly ConcurrentDictionary<string, DateTime> _trackedMints = new();

    public V4SubscriptionManager(
        ITokenTradeStream stream,
        ILogger<V4SubscriptionManager> logger,
        IOptions<SolanaOptions> options)
    {
        _stream = stream;
        _logger = logger;
        _maxCapacity = options.Value.V4MaxTrackedMints;
        _trackingWindow = TimeSpan.FromMinutes(options.Value.V4TrackingWindowMinutes);
    }

    public int TrackedCount => _trackedMints.Count;
    public int MaxCapacity => _maxCapacity;

    public async Task SubscribeAsync(string mint, CancellationToken ct = default)
    {
        if (string.IsNullOrEmpty(mint)) return;

        // Pokud uz tracked, jen update timestamp (LRU refresh).
        if (_trackedMints.ContainsKey(mint))
        {
            _trackedMints[mint] = DateTime.UtcNow;
            return;
        }

        // Capacity check + eviction nejstaršího.
        if (_trackedMints.Count >= _maxCapacity)
        {
            await EvictOldestAsync(ct);
        }

        _trackedMints[mint] = DateTime.UtcNow;
        await _stream.SubscribeMintsAsync(new[] { mint }, ct);
        _logger.LogInformation("V4 subscribed mint {Mint} (tracked={Tracked}/{Max})", mint, _trackedMints.Count, _maxCapacity);
    }

    public async Task UnsubscribeAsync(string mint, CancellationToken ct = default)
    {
        if (!_trackedMints.TryRemove(mint, out _)) return;
        await _stream.UnsubscribeMintsAsync(new[] { mint }, ct);
        _logger.LogInformation("V4 unsubscribed mint {Mint} (tracked={Tracked}/{Max})", mint, _trackedMints.Count, _maxCapacity);
    }

    public IReadOnlyList<string> GetTrackedMints() => _trackedMints.Keys.ToList();

    /// <summary>Pro V4VelocityWorker — vrátí mints jejichž tracking window expired.</summary>
    public IReadOnlyList<string> GetExpiredMints()
    {
        var threshold = DateTime.UtcNow - _trackingWindow;
        return _trackedMints
            .Where(kvp => kvp.Value < threshold)
            .Select(kvp => kvp.Key)
            .ToList();
    }

    private async Task EvictOldestAsync(CancellationToken ct)
    {
        var oldest = _trackedMints.MinBy(kvp => kvp.Value);
        if (oldest.Key != null)
        {
            await UnsubscribeAsync(oldest.Key, ct);
        }
    }
}
