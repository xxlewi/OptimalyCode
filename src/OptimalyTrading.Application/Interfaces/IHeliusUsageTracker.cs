namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Tracker pro Helius API quota. Tracker je singleton + in-memory bucket counter,
/// flushuje do DB každých 60s. Používá ho HeliusUsageHandler (DelegatingHandler na HttpClient).
///
/// Source dimension umožňuje per-strategy attribution (jaký worker žere kolik quoty).
/// </summary>
public interface IHeliusUsageTracker
{
    /// <summary>Increment counter pro daný source. Volá DelegatingHandler.</summary>
    void Track(string source, bool isError);

    /// <summary>Aktuální in-memory snapshot (před flush). Pro real-time UI dashboard.</summary>
    IReadOnlyDictionary<string, long> GetSnapshot();

    /// <summary>Total dnešní spotřeba (z DB + in-memory).</summary>
    Task<long> GetTodayUsageAsync(CancellationToken ct = default);

    /// <summary>Total měsíční spotřeba (kalendářní měsíc, z DB + in-memory).</summary>
    Task<long> GetThisMonthUsageAsync(CancellationToken ct = default);

    /// <summary>Per-source breakdown za posledních N hodin.</summary>
    Task<IReadOnlyList<(string Source, long Count)>> GetBreakdownAsync(int hoursBack, CancellationToken ct = default);

    /// <summary>Flush in-memory bucket do DB. Volá HeliusUsageFlusher hosted service každých 60s.</summary>
    Task FlushAsync(CancellationToken ct = default);
}

/// <summary>Helper konstanty pro source identifier (type-safe namísto magic strings).</summary>
public static class HeliusUsageSource
{
    public const string V1 = "v1-security";
    public const string V2 = "v2-dev-wallet";
    public const string V3 = "v3-holders";
    public const string V5 = "v5-smart-money";
    public const string Funder = "wallet-funder";
    public const string SmartMoneyWatcher = "sm-watcher";  // Phase 8.2 WS subscriber
    public const string Execution = "execution";            // Phase 8.5 real buy/sell
    public const string Manual = "manual";
    public const string Other = "other";
}
