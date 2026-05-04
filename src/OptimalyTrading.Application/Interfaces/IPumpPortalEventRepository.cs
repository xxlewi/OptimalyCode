using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IPumpPortalEventRepository
{
    Task AddAsync(PumpPortalCreateEventEntity entity, CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);

    Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default);
}
