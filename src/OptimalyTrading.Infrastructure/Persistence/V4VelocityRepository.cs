using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class V4VelocityRepository : IV4VelocityRepository
{
    private readonly TradingDbContext _db;

    public V4VelocityRepository(TradingDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(V4VelocityCheckEntity entity, CancellationToken ct = default)
    {
        _db.V4VelocityChecks.Add(entity);
        await _db.SaveChangesAsync(ct);
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.V4VelocityChecks.CountAsync(ct);

    public Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        _db.V4VelocityChecks.CountAsync(x => x.CheckedAtUtc >= sinceUtc, ct);

    public Task<int> CountByScoreSinceAsync(DateTime sinceUtc, int minScore, CancellationToken ct = default) =>
        _db.V4VelocityChecks.CountAsync(x => x.CheckedAtUtc >= sinceUtc && x.Score >= minScore, ct);

    public async Task<IReadOnlyList<V4VelocityCheckEntity>> GetRecentAsync(int max, CancellationToken ct = default) =>
        await _db.V4VelocityChecks
            .OrderByDescending(x => x.CheckedAtUtc)
            .Take(max)
            .ToListAsync(ct);

    public async Task<(int Low, int Mid, int High)> GetScoreBucketsAsync(int sinceHours, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow.AddHours(-sinceHours);
        var groups = await _db.V4VelocityChecks
            .Where(x => x.CheckedAtUtc >= since)
            .GroupBy(x => x.Score < 4 ? 0 : x.Score < 7 ? 1 : 2)
            .Select(g => new { Bucket = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        var low = groups.FirstOrDefault(g => g.Bucket == 0)?.Count ?? 0;
        var mid = groups.FirstOrDefault(g => g.Bucket == 1)?.Count ?? 0;
        var high = groups.FirstOrDefault(g => g.Bucket == 2)?.Count ?? 0;
        return (low, mid, high);
    }

    public Task<int> CountChecksWithDataSinceAsync(string mint, DateTime sinceUtc, CancellationToken ct = default) =>
        _db.V4VelocityChecks.CountAsync(x => x.Mint == mint && x.CheckedAtUtc >= sinceUtc && x.TradeCount5m > 0, ct);

    public async Task<IReadOnlyList<V4AccuracyRow>> GetAccuracyReportAsync(int sinceHours, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow.AddHours(-sinceHours);
        // Materialize do paměti (3 buckets × 4 stati = 12 počtů, malé).
        var rows = await _db.V4VelocityChecks
            .Where(x => x.CheckedAtUtc >= since && x.OutcomeStatus1h != 0)
            .Select(x => new { Bucket = x.Score < 4 ? 0 : x.Score < 7 ? 1 : 2, x.OutcomeStatus1h })
            .ToListAsync(ct);

        var result = new List<V4AccuracyRow>();
        for (int b = 0; b <= 2; b++)
        {
            var bucketRows = rows.Where(r => r.Bucket == b).ToList();
            var pump = bucketRows.Count(r => r.OutcomeStatus1h == 1);
            var neutral = bucketRows.Count(r => r.OutcomeStatus1h == 2);
            var dump = bucketRows.Count(r => r.OutcomeStatus1h == 3);
            // Unknown se neukládá s != 0 filtrem — ignored
            result.Add(new V4AccuracyRow(b, pump, neutral, dump, 0));
        }
        return result;
    }
}
