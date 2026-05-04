using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class V1SecurityCheckRepository : IV1SecurityCheckRepository
{
    private readonly TradingDbContext _db;

    public V1SecurityCheckRepository(TradingDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(V1SecurityCheckEntity entity, CancellationToken ct = default)
    {
        _db.V1SecurityChecks.Add(entity);
        await _db.SaveChangesAsync(ct);
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.V1SecurityChecks.CountAsync(ct);

    public Task<int> CountPassedAsync(CancellationToken ct = default) =>
        _db.V1SecurityChecks.CountAsync(x => x.PassedV1, ct);

    public Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        _db.V1SecurityChecks.CountAsync(x => x.CheckedAtUtc >= sinceUtc, ct);

    public async Task<IReadOnlyList<V1SecurityCheckEntity>> GetRecentAsync(int max, CancellationToken ct = default) =>
        await _db.V1SecurityChecks
            .OrderByDescending(x => x.CheckedAtUtc)
            .Take(max)
            .ToListAsync(ct);
}
