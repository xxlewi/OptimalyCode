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
}
