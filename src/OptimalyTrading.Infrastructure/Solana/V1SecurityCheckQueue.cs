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
    private const int MaxQueue = 2000;
    private const int MaxSeenMints = 10_000;

    private readonly Channel<V1CheckRequest> _channel = Channel.CreateBounded<V1CheckRequest>(
        new BoundedChannelOptions(MaxQueue)
        {
            // Wait misto DropOldest = nikdy neztratime token. Writer se na chvili zablokuje.
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false
        });

    // LRU dedup: ConcurrentDictionary + queue order. Pri prekroceni MaxSeenMints odebereme nejstarsi.
    private readonly ConcurrentDictionary<string, byte> _seenMints = new();
    private readonly ConcurrentQueue<string> _seenOrder = new();

    private int _pendingCount;
    private int _overflowCount;
    private int _droppedDuplicates;

    public int PendingCount => Volatile.Read(ref _pendingCount);
    public int OverflowCount => Volatile.Read(ref _overflowCount);
    public int DroppedDuplicates => Volatile.Read(ref _droppedDuplicates);

    public ChannelReader<V1CheckRequest> Reader => _channel.Reader;

    public void Enqueue(V1CheckRequest request)
    {
        if (string.IsNullOrEmpty(request.Mint)) return;
        if (!_seenMints.TryAdd(request.Mint, 0))
        {
            Interlocked.Increment(ref _droppedDuplicates);
            return;
        }

        _seenOrder.Enqueue(request.Mint);
        EvictOldestIfFull();

        // TryWrite pro Wait-mode channel: pokud full, vratime false (writer caller je sync,
        // nemuzeme blokovat). Loggujeme overflow event.
        if (_channel.Writer.TryWrite(request))
        {
            Interlocked.Increment(ref _pendingCount);
        }
        else
        {
            Interlocked.Increment(ref _overflowCount);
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
