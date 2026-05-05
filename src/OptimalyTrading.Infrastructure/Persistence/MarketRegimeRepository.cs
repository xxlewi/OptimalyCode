using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class MarketRegimeRepository : IMarketRegimeRepository
{
    private readonly TradingDbContext _db;

    public MarketRegimeRepository(TradingDbContext db) => _db = db;

    public async Task AddAsync(MarketRegimeSnapshotEntity entity, CancellationToken ct = default)
    {
        _db.MarketRegimeSnapshots.Add(entity);
        await _db.SaveChangesAsync(ct);
    }

    public Task<MarketRegimeSnapshotEntity?> GetLatestAsync(int windowHours, CancellationToken ct = default) =>
        _db.MarketRegimeSnapshots
            .Where(x => x.WindowHours == windowHours)
            .OrderByDescending(x => x.SnapshotAtUtc)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<MarketRegimeSnapshotEntity>> GetTimelineAsync(int windowHours, DateTime sinceUtc, CancellationToken ct = default) =>
        await _db.MarketRegimeSnapshots
            .Where(x => x.WindowHours == windowHours && x.SnapshotAtUtc >= sinceUtc)
            .OrderBy(x => x.SnapshotAtUtc)
            .ToListAsync(ct);
}
