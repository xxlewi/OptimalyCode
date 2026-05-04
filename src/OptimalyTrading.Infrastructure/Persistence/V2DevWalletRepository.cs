using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class V2DevWalletRepository : IV2DevWalletRepository
{
    private readonly TradingDbContext _db;

    public V2DevWalletRepository(TradingDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(V2DevWalletCheckEntity entity, CancellationToken ct = default)
    {
        _db.V2DevWalletChecks.Add(entity);
        await _db.SaveChangesAsync(ct);
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.V2DevWalletChecks.CountAsync(ct);

    public Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        _db.V2DevWalletChecks.CountAsync(x => x.CheckedAtUtc >= sinceUtc, ct);

    public Task<int> CountByScoreSinceAsync(DateTime sinceUtc, int minScore, CancellationToken ct = default) =>
        _db.V2DevWalletChecks.CountAsync(x => x.CheckedAtUtc >= sinceUtc && x.Score >= minScore, ct);

    public async Task<IReadOnlyList<V2DevWalletCheckEntity>> GetRecentAsync(int max, CancellationToken ct = default) =>
        await _db.V2DevWalletChecks
            .OrderByDescending(x => x.CheckedAtUtc)
            .Take(max)
            .ToListAsync(ct);

    public async Task<(int Low, int Mid, int High)> GetScoreBucketsAsync(int sinceHours, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow.AddHours(-sinceHours);
        var groups = await _db.V2DevWalletChecks
            .Where(x => x.CheckedAtUtc >= since)
            .GroupBy(x => x.Score < 4 ? 0 : x.Score < 7 ? 1 : 2)
            .Select(g => new { Bucket = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var low = groups.FirstOrDefault(g => g.Bucket == 0)?.Count ?? 0;
        var mid = groups.FirstOrDefault(g => g.Bucket == 1)?.Count ?? 0;
        var high = groups.FirstOrDefault(g => g.Bucket == 2)?.Count ?? 0;
        return (low, mid, high);
    }
}
