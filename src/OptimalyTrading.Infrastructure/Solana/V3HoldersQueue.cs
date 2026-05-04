using System.Collections.Concurrent;
using System.Threading.Channels;
using OptimalyTrading.Application.Interfaces;

namespace OptimalyTrading.Infrastructure.Solana;

public sealed class V3HoldersQueue : IV3HoldersQueue
{
    private const int MaxQueue = 2000;
    private const int MaxSeenKeys = 10_000;

    private readonly Channel<V3CheckRequest> _channel = Channel.CreateBounded<V3CheckRequest>(
        new BoundedChannelOptions(MaxQueue)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false
        });

    private readonly ConcurrentDictionary<string, byte> _seenMints = new();
    private readonly ConcurrentQueue<string> _seenOrder = new();

    private int _pendingCount;
    private int _overflowCount;
    private int _droppedDuplicates;

    public int PendingCount => Volatile.Read(ref _pendingCount);
    public int OverflowCount => Volatile.Read(ref _overflowCount);
    public int DroppedDuplicates => Volatile.Read(ref _droppedDuplicates);

    public ChannelReader<V3CheckRequest> Reader => _channel.Reader;

    public void Enqueue(V3CheckRequest request)
    {
        if (string.IsNullOrEmpty(request.Mint)) return;
        if (!_seenMints.TryAdd(request.Mint, 0))
        {
            Interlocked.Increment(ref _droppedDuplicates);
            return;
        }

        _seenOrder.Enqueue(request.Mint);
        EvictOldestIfFull();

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

    /// <summary>Odstraní z dedup setu — umožní retry po RPC failure.</summary>
    internal void Forget(string mint) => _seenMints.TryRemove(mint, out _);

    private void EvictOldestIfFull()
    {
        while (_seenMints.Count > MaxSeenKeys && _seenOrder.TryDequeue(out var oldMint))
        {
            _seenMints.TryRemove(oldMint, out _);
        }
    }
}
