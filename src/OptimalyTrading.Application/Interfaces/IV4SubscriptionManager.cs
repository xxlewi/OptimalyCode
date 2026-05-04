namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Spravuje LRU pool sledovaných mintů pro V4 velocity tracking.
/// PumpPortal subscribeTokenTrade WebSocket support pro ~200 connections,
/// my omezujeme na 50-100 současně (LRU eviction).
/// Nový subscribe → expire nejstarší (po N minutách / migration / capacity).
/// </summary>
public interface IV4SubscriptionManager
{
    /// <summary>Přidá mint do tracking pool. Pokud je full, evict nejstarší.</summary>
    Task SubscribeAsync(string mint, CancellationToken ct = default);

    /// <summary>Odebere mint z tracking pool (po migraci nebo timeout).</summary>
    Task UnsubscribeAsync(string mint, CancellationToken ct = default);

    /// <summary>Aktuální počet sledovaných mintů.</summary>
    int TrackedCount { get; }

    /// <summary>Snapshot sledovaných mintů (pro V4 worker iteraci).</summary>
    IReadOnlyList<string> GetTrackedMints();

    /// <summary>Mints jejichž tracking window vypršel — V4 worker je auto-unsubscribuje.</summary>
    IReadOnlyList<string> GetExpiredMints();

    /// <summary>Maximum capacity (LRU limit).</summary>
    int MaxCapacity { get; }
}
