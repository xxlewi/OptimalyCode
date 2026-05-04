using System.Collections.Concurrent;
using System.Threading.Channels;
using OptimalyTrading.Application.Interfaces;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Thread-safe fronta + LRU dedup pro V2 dev wallet checks.
/// Singleton service. Worker konzumuje pres ChannelReader exposed property.
/// Dedup je per-(mint, devWallet) — same dev může vytvořit víc tokens, každý chceme zkontrolovat.
/// </summary>
public sealed class V2DevWalletQueue : IV2DevWalletQueue
{
    private const int MaxQueue = 2000;
    private const int MaxSeenKeys = 10_000;

    private readonly Channel<V2CheckRequest> _channel = Channel.CreateBounded<V2CheckRequest>(
        new BoundedChannelOptions(MaxQueue)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false
        });

    private readonly ConcurrentDictionary<string, byte> _seenKeys = new();
    private readonly ConcurrentQueue<string> _seenOrder = new();

    private int _pendingCount;
    private int _overflowCount;
    private int _droppedDuplicates;

    public int PendingCount => Volatile.Read(ref _pendingCount);
    public int OverflowCount => Volatile.Read(ref _overflowCount);
    public int DroppedDuplicates => Volatile.Read(ref _droppedDuplicates);

    public ChannelReader<V2CheckRequest> Reader => _channel.Reader;

    public void Enqueue(V2CheckRequest request)
    {
        if (string.IsNullOrEmpty(request.Mint) || string.IsNullOrEmpty(request.DevWallet)) return;

        var key = $"{request.Mint}|{request.DevWallet}";
        if (!_seenKeys.TryAdd(key, 0))
        {
            Interlocked.Increment(ref _droppedDuplicates);
            return;
        }

        _seenOrder.Enqueue(key);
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

    /// <summary>Odstraní z dedup setu — umožní retry, pokud byl token zpracován ale s RPC failure.</summary>
    internal void Forget(string mint, string devWallet)
    {
        var key = $"{mint}|{devWallet}";
        _seenKeys.TryRemove(key, out _);
    }

    private void EvictOldestIfFull()
    {
        while (_seenKeys.Count > MaxSeenKeys && _seenOrder.TryDequeue(out var oldKey))
        {
            _seenKeys.TryRemove(oldKey, out _);
        }
    }
}
