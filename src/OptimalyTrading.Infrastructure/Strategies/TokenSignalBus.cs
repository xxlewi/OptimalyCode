using System.Threading.Channels;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;

namespace OptimalyTrading.Infrastructure.Strategies;

/// <summary>
/// Singleton, in-memory <see cref="ITokenSignalBus"/> nad <see cref="Channel{T}"/>.
///
/// Capacity: 256, FullMode=DropOldest. Důvod: producer (strategy) je hot-path z WS handleru —
/// nemůže blokovat. Pokud konzument (StrategySignalConsumerWorker) vypadne nebo je pomalý,
/// raději ztratíme nejstarší signál (irelevantní) než blokovat WS thread.
/// </summary>
public sealed class TokenSignalBus : ITokenSignalBus
{
    private readonly Channel<TokenSignal> _channel = Channel.CreateBounded<TokenSignal>(
        new BoundedChannelOptions(256)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true,
            SingleWriter = false
        });

    public ValueTask PublishAsync(TokenSignal signal, CancellationToken ct = default)
    {
        return _channel.Writer.WriteAsync(signal, ct);
    }

    public IAsyncEnumerable<TokenSignal> ReadAllAsync(CancellationToken ct = default)
    {
        return _channel.Reader.ReadAllAsync(ct);
    }
}
