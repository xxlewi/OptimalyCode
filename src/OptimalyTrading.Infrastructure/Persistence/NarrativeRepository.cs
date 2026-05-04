using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class NarrativeRepository : INarrativeRepository
{
    private readonly TradingDbContext _db;

    public NarrativeRepository(TradingDbContext db)
    {
        _db = db;
    }

    public async Task AddBatchAsync(IEnumerable<NarrativeStateEntity> states, CancellationToken ct = default)
    {
        await _db.NarrativeStates.AddRangeAsync(states, ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyDictionary<int, NarrativeStateEntity>> GetLatestByCategoryAsync(CancellationToken ct = default)
    {
        // Latest row per category — group by + first ordered desc (small table, OK).
        var rows = await _db.NarrativeStates
            .GroupBy(s => s.Category)
            .Select(g => g.OrderByDescending(s => s.ComputedAtUtc).First())
            .ToListAsync(ct);
        return rows.ToDictionary(r => r.Category, r => r);
    }

    public Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        _db.NarrativeStates.CountAsync(s => s.ComputedAtUtc >= sinceUtc, ct);

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.NarrativeStates.CountAsync(ct);
}
