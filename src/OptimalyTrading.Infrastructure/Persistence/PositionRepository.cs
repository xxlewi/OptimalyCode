using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class PositionRepository : IPositionRepository
{
    private readonly TradingDbContext _db;

    public PositionRepository(TradingDbContext db)
    {
        _db = db;
    }

    public Task<PositionEntity?> GetByMintAsync(string mint, CancellationToken ct = default) =>
        _db.Positions.FirstOrDefaultAsync(p => p.Mint == mint, ct);

    public async Task<IReadOnlyList<PositionEntity>> GetOpenAsync(CancellationToken ct = default) =>
        await _db.Positions
            .Where(p => p.Status == (int)PositionStatus.Open)
            .OrderByDescending(p => p.EntryAtUtc)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<PositionEntity>> GetRecentAsync(int max, CancellationToken ct = default) =>
        await _db.Positions
            .OrderByDescending(p => p.EntryAtUtc)
            .Take(max)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<PositionEntity>> GetClosedSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        await _db.Positions
            .Where(p => p.Status == (int)PositionStatus.Closed && p.ClosedAtUtc >= sinceUtc)
            .OrderByDescending(p => p.ClosedAtUtc)
            .ToListAsync(ct);

    public Task<int> CountOpenAsync(CancellationToken ct = default) =>
        _db.Positions.CountAsync(p => p.Status == (int)PositionStatus.Open, ct);

    public Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        _db.Positions.CountAsync(p => p.EntryAtUtc >= sinceUtc, ct);

    public async Task<decimal> GetTodayRealizedPnLUsdAsync(CancellationToken ct = default)
    {
        // SumAsync vrátí 0 pro empty set — DefaultIfEmpty není potřeba (a EF Core ho neumí přeložit).
        var since = DateTime.UtcNow.Date;
        return await _db.Positions
            .Where(p => p.ClosedAtUtc != null && p.ClosedAtUtc >= since)
            .SumAsync(p => p.RealizedPnLUsd, ct);
    }

    public async Task AddAsync(PositionEntity entity, CancellationToken ct = default)
    {
        await _db.Positions.AddAsync(entity, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(PositionEntity entity, CancellationToken ct = default)
    {
        _db.Positions.Update(entity);
        await _db.SaveChangesAsync(ct);
    }
}
