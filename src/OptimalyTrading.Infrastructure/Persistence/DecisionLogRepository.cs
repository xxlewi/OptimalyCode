using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class DecisionLogRepository : IDecisionLogRepository
{
    private readonly TradingDbContext _db;

    public DecisionLogRepository(TradingDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<DecisionLogEntity>> InsertNewAsync(IEnumerable<DecisionLogEntity> decisions, CancellationToken ct = default)
    {
        var list = decisions.ToList();
        if (list.Count == 0) return Array.Empty<DecisionLogEntity>();

        var mints = list.Select(d => d.Mint).ToList();
        var existing = await _db.DecisionLogs
            .Where(d => mints.Contains(d.Mint))
            .Select(d => d.Mint)
            .ToListAsync(ct);
        var existingSet = existing.ToHashSet();

        var toAdd = list.Where(d => !existingSet.Contains(d.Mint)).ToList();
        if (toAdd.Count == 0) return Array.Empty<DecisionLogEntity>();

        await _db.DecisionLogs.AddRangeAsync(toAdd, ct);
        await _db.SaveChangesAsync(ct);
        return toAdd;
    }

    public async Task UpdateOutcomeAsync(long id, decimal? peak1h, decimal? peak4h, decimal? peak24h, int rating, CancellationToken ct = default)
    {
        var entity = await _db.DecisionLogs.FirstOrDefaultAsync(d => d.Id == id, ct);
        if (entity == null) return;

        entity.PeakMultiplier1h = peak1h ?? entity.PeakMultiplier1h;
        entity.PeakMultiplier4h = peak4h ?? entity.PeakMultiplier4h;
        entity.PeakMultiplier24h = peak24h ?? entity.PeakMultiplier24h;
        entity.Rating = rating;
        entity.RatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(ct);
    }

    public async Task<HashSet<string>> GetExistingMintsAsync(IEnumerable<string> mints, CancellationToken ct = default)
    {
        var list = mints.ToList();
        if (list.Count == 0) return new HashSet<string>();

        var existing = await _db.DecisionLogs
            .Where(d => list.Contains(d.Mint))
            .Select(d => d.Mint)
            .ToListAsync(ct);
        return existing.ToHashSet();
    }

    public async Task<IReadOnlyList<DecisionLogEntity>> GetPendingForRatingAsync(int minOlderThanMinutes, int max, CancellationToken ct = default)
    {
        var cutoff = DateTime.UtcNow.AddMinutes(-minOlderThanMinutes);
        return await _db.DecisionLogs
            .Where(d => d.DecidedAtUtc <= cutoff && d.Rating == (int)DecisionRating.Pending)
            .OrderBy(d => d.DecidedAtUtc)
            .Take(max)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<DecisionLogEntity>> GetRecentAsync(int max, CancellationToken ct = default) =>
        await _db.DecisionLogs
            .OrderByDescending(d => d.DecidedAtUtc)
            .Take(max)
            .ToListAsync(ct);

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.DecisionLogs.CountAsync(ct);

    public Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        _db.DecisionLogs.CountAsync(d => d.DecidedAtUtc >= sinceUtc, ct);

    public async Task<(int correctBuy, int failedBuy, int correctSkip, int missedGem, int pending)> GetRatingDistributionAsync(int sinceHours, CancellationToken ct = default)
    {
        var since = DateTime.UtcNow.AddHours(-sinceHours);
        var groups = await _db.DecisionLogs
            .Where(d => d.DecidedAtUtc >= since)
            .GroupBy(d => d.Rating)
            .Select(g => new { Rating = g.Key, Count = g.Count() })
            .ToListAsync(ct);
        return (
            groups.FirstOrDefault(g => g.Rating == (int)DecisionRating.CorrectBuy)?.Count ?? 0,
            groups.FirstOrDefault(g => g.Rating == (int)DecisionRating.FailedBuy)?.Count ?? 0,
            groups.FirstOrDefault(g => g.Rating == (int)DecisionRating.CorrectSkip)?.Count ?? 0,
            groups.FirstOrDefault(g => g.Rating == (int)DecisionRating.MissedGem)?.Count ?? 0,
            groups.FirstOrDefault(g => g.Rating == (int)DecisionRating.Pending)?.Count ?? 0
        );
    }
}
