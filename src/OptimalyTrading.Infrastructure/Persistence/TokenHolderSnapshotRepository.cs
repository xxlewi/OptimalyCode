using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class TokenHolderSnapshotRepository : ITokenHolderSnapshotRepository
{
    private readonly TradingDbContext _db;

    public TokenHolderSnapshotRepository(TradingDbContext db)
    {
        _db = db;
    }

    public async Task AddBatchAsync(IEnumerable<TokenHolderSnapshotEntity> snapshots, CancellationToken ct = default)
    {
        _db.TokenHolderSnapshots.AddRange(snapshots);
        await _db.SaveChangesAsync(ct);
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.TokenHolderSnapshots.CountAsync(ct);

    public async Task<IReadOnlyList<TokenHolderSnapshotEntity>> GetLatestForMintAsync(string mint, CancellationToken ct = default)
    {
        // Latest snapshot timestamp pro daný mint
        var latestTime = await _db.TokenHolderSnapshots
            .Where(s => s.Mint == mint)
            .OrderByDescending(s => s.SnapshotAtUtc)
            .Select(s => s.SnapshotAtUtc)
            .FirstOrDefaultAsync(ct);

        if (latestTime == default) return Array.Empty<TokenHolderSnapshotEntity>();

        return await _db.TokenHolderSnapshots
            .Where(s => s.Mint == mint && s.SnapshotAtUtc == latestTime)
            .OrderBy(s => s.Rank)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TokenHolderSnapshotEntity>> GetRecentAsync(int max, CancellationToken ct = default) =>
        await _db.TokenHolderSnapshots
            .OrderByDescending(s => s.SnapshotAtUtc)
            .Take(max)
            .ToListAsync(ct);
}
