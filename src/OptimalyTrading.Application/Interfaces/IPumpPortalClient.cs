using OptimalyTrading.Application.Models;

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
}
