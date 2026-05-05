using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Stream tradů z PumpPortal subscribeTokenTrade WebSocket.
/// Singleton service drží 1 connection, dynamicky přidává/odebírá mints přes subscribe payload.
/// </summary>
public interface ITokenTradeStream
{
    /// <summary>Přidá mint do active subscription set (additive subscribe payload).</summary>
    Task SubscribeMintsAsync(IReadOnlyList<string> mints, CancellationToken ct = default);

    /// <summary>Odebere mint z active subscription (unsubscribe payload).</summary>
    Task UnsubscribeMintsAsync(IReadOnlyList<string> mints, CancellationToken ct = default);

    /// <summary>Connection state stejne jako PumpPortalClient.</summary>
    string ConnectionState { get; }

    /// <summary>Total trades persistované v session.</summary>
    int TotalTradesReceived { get; }

    /// <summary>
    /// Phase 8.2+ broadcast — fan-out parsed trades pro fast-track strategie
    /// (Smart Money Follow, Cluster Sniper). Každý subscriber dostane svůj BoundedChannel
    /// (kapacita 1024, DropOldest při backpressure). Subscription se ukončí na <c>ct</c> cancel.
    /// </summary>
    IAsyncEnumerable<TokenTradeEntity> SubscribeAsync(CancellationToken ct = default);
}
