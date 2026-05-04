using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class V6SocialRepository : IV6SocialRepository
{
    private readonly TradingDbContext _db;

    public V6SocialRepository(TradingDbContext db)
    {
        _db = db;
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.V6SocialChecks.CountAsync(ct);

    public async Task AddAsync(V6SocialCheckEntity entity, CancellationToken ct = default)
    {
        _db.V6SocialChecks.Add(entity);
        await _db.SaveChangesAsync(ct);
    }

    public Task<V6SocialCheckEntity?> GetLatestForMintAsync(string mint, CancellationToken ct = default) =>
        _db.V6SocialChecks
            .Where(c => c.Mint == mint)
            .OrderByDescending(c => c.CheckedAtUtc)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<V6SocialCheckEntity>> GetRecentAsync(int max, CancellationToken ct = default) =>
        await _db.V6SocialChecks
            .OrderByDescending(c => c.Score)
            .ThenByDescending(c => c.CheckedAtUtc)
            .Take(max)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<string>> GetUntrackedMintsAsync(IReadOnlyList<string> candidates, CancellationToken ct = default)
    {
        var tracked = await _db.V6SocialChecks
            .Where(c => candidates.Contains(c.Mint))
            .Select(c => c.Mint)
            .Distinct()
            .ToListAsync(ct);
        var trackedSet = tracked.ToHashSet();
        return candidates.Where(m => !trackedSet.Contains(m)).ToList();
    }

    public async Task<(int Low, int Mid, int High)> GetScoreBucketsAsync(int sinceHours, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow.AddHours(-sinceHours);
        var groups = await _db.V6SocialChecks
            .Where(c => c.CheckedAtUtc >= since)
            .GroupBy(c => c.Score < 4 ? 0 : c.Score < 7 ? 1 : 2)
            .Select(g => new { Bucket = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var low = groups.FirstOrDefault(g => g.Bucket == 0)?.Count ?? 0;
        var mid = groups.FirstOrDefault(g => g.Bucket == 1)?.Count ?? 0;
        var high = groups.FirstOrDefault(g => g.Bucket == 2)?.Count ?? 0;
        return (low, mid, high);
    }
}
