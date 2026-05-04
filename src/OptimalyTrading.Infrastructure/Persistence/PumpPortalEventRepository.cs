using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class PumpPortalEventRepository : IPumpPortalEventRepository
{
    private readonly TradingDbContext _db;

    public PumpPortalEventRepository(TradingDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(PumpPortalCreateEventEntity entity, CancellationToken ct = default)
    {
        _db.PumpPortalCreateEvents.Add(entity);
        await _db.SaveChangesAsync(ct);
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.PumpPortalCreateEvents.CountAsync(ct);

    public Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        _db.PumpPortalCreateEvents.CountAsync(e => e.ReceivedAtUtc >= sinceUtc, ct);
}
