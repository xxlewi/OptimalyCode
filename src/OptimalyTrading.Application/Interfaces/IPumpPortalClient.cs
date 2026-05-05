using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IPumpPortalClient
{
    event Action<RawMessageDto>? OnMessage;
    event Action<string>? OnConnectionStateChanged;

    string ConnectionState { get; }
    DateTimeOffset? ConnectedSinceUtc { get; }
    int TotalMessagesReceived { get; }
    int TotalMessagesPersisted { get; }
    DateTimeOffset? LastMessageAtUtc { get; }

    /// <summary>Posledních N raw zpráv pro debug view (newest first).</summary>
    IReadOnlyList<RawMessageDto> GetRecentMessages(int max = 100);

    /// <summary>
    /// Phase 8.3+ broadcast — fan-out parsed create events pro fast-track strategie
    /// (Reputation Gate). Per-subscriber bounded Channel (256 / DropOldest). Subscription
    /// se ukončí na <c>ct</c> cancel.
    /// </summary>
    IAsyncEnumerable<PumpPortalCreateEventEntity> SubscribeCreateEventsAsync(CancellationToken ct = default);
}
