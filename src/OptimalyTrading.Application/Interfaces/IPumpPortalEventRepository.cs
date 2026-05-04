using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IPumpPortalEventRepository
{
    Task AddAsync(PumpPortalCreateEventEntity entity, CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default);

    /// <summary>Pocet eventu od stejneho dev walletu od daneho casu (pro V2 burst pattern).</summary>
    Task<int> CountByDevWalletSinceAsync(string devWallet, DateTime sinceUtc, CancellationToken ct = default);
}
