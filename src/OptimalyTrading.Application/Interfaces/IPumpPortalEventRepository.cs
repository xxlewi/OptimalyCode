using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IPumpPortalEventRepository
{
    Task AddAsync(PumpPortalCreateEventEntity entity, CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default);

    /// <summary>Pocet eventu od stejneho dev walletu od daneho casu (pro V2 burst pattern).</summary>
    Task<int> CountByDevWalletSinceAsync(string devWallet, DateTime sinceUtc, CancellationToken ct = default);

    /// <summary>
    /// Phase D: Dev reputation history — kolik past tokens tento dev vytvořil + jejich V4 outcome stats.
    /// Vrací (pastTokensCount, pumpCount, avgPeakMultiplier). Aktuální mint je vyloučen.
    /// </summary>
    Task<(int PastTokensCount, int PumpCount, decimal AvgPeakMultiplier)> GetDevHistoryAsync(
        string devWallet, string excludeMint, CancellationToken ct = default);

    /// <summary>
    /// Phase 8.3 Reputation Gate bulk loader — najde dev wallets s history (≥minTokens unique mints,
    /// ≥minPumps z nich měly Pump outcome, AvgPeakMultiplier ≥ minAvgPeak). Single in-memory aggregation
    /// nad 2 GROUP BY queries (events + V4 outcomes). Cache se v ReputationGateStrategy refreshuje 5min.
    /// </summary>
    Task<IReadOnlyDictionary<string, TrustedDevStats>> GetTrustedDevWalletsAsync(
        int minTokens,
        int minPumps,
        decimal minAvgPeakMultiplier,
        CancellationToken ct = default);
}

/// <summary>Aggregated stats per trusted dev wallet pro Phase 8.3 Reputation Gate.</summary>
public sealed record TrustedDevStats(int PastTokensCount, int PumpCount, decimal AvgPeakMultiplier);
