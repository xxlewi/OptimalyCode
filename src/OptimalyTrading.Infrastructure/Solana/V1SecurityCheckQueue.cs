using System.Collections.Concurrent;
using System.Threading.Channels;
using OptimalyTrading.Application.Interfaces;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Thread-safe fronta + LRU dedup pro V1 security checks.
/// Singleton service. Worker konzumuje pres ChannelReader exposed property.
/// </summary>
public sealed class V1SecurityCheckQueue : IV1SecurityCheckQueue
{
    private const int MaxQueue = 1000;
    private const int MaxSeenMints = 10_000;

    private readonly Channel<V1CheckRequest> _channel = Channel.CreateBounded<V1CheckRequest>(
        new BoundedChannelOptions(MaxQueue)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = false,
            SingleWriter = false
        });

    // LRU dedup: ConcurrentDictionary + queue order. Pri prekroceni MaxSeenMints odebereme nejstarsi.
    private readonly ConcurrentDictionary<string, byte> _seenMints = new();
    private readonly ConcurrentQueue<string> _seenOrder = new();

    private int _pendingCount;

    public int PendingCount => Volatile.Read(ref _pendingCount);

    public ChannelReader<V1CheckRequest> Reader => _channel.Reader;

    public void Enqueue(V1CheckRequest request)
    {
        if (string.IsNullOrEmpty(request.Mint)) return;
        if (!_seenMints.TryAdd(request.Mint, 0)) return; // duplicate

        _seenOrder.Enqueue(request.Mint);
        EvictOldestIfFull();

        if (_channel.Writer.TryWrite(request))
        {
            Interlocked.Increment(ref _pendingCount);
        }
    }

    internal void DecrementPending() => Interlocked.Decrement(ref _pendingCount);

    private void EvictOldestIfFull()
    {
        while (_seenMints.Count > MaxSeenMints && _seenOrder.TryDequeue(out var oldMint))
        {
            _seenMints.TryRemove(oldMint, out _);
        }
    }
}
