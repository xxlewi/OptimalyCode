using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class WalletCoBuyerRepository : IWalletCoBuyerRepository
{
    private readonly TradingDbContext _db;

    public WalletCoBuyerRepository(TradingDbContext db)
    {
        _db = db;
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.WalletCoBuyerEdges.CountAsync(ct);

    public async Task UpsertBatchAsync(IEnumerable<WalletCoBuyerEdgeEntity> edges, CancellationToken ct = default)
    {
        var pairKeys = edges.Select(e => new { e.WalletA, e.WalletB }).ToList();
        var existing = await _db.WalletCoBuyerEdges
            .Where(e => pairKeys.Select(p => p.WalletA).Contains(e.WalletA)
                     && pairKeys.Select(p => p.WalletB).Contains(e.WalletB))
            .ToListAsync(ct);

        var existingMap = existing.ToDictionary(e => (e.WalletA, e.WalletB));

        foreach (var edge in edges)
        {
            if (existingMap.TryGetValue((edge.WalletA, edge.WalletB), out var ent))
            {
                ent.SharedTokensCount = edge.SharedTokensCount;
                ent.SharedWinningTokensCount = edge.SharedWinningTokensCount;
                ent.LastUpdatedAtUtc = edge.LastUpdatedAtUtc;
            }
            else
            {
                _db.WalletCoBuyerEdges.Add(edge);
            }
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<WalletCoBuyerEdgeEntity>> GetEdgesForWalletAsync(string address, int max, CancellationToken ct = default) =>
        await _db.WalletCoBuyerEdges
            .Where(e => e.WalletA == address || e.WalletB == address)
            .OrderByDescending(e => e.SharedWinningTokensCount)
            .ThenByDescending(e => e.SharedTokensCount)
            .Take(max)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<WalletCoBuyerEdgeEntity>> GetTopWinningPairsAsync(int max, CancellationToken ct = default) =>
        await _db.WalletCoBuyerEdges
            .Where(e => e.SharedWinningTokensCount > 0)
            .OrderByDescending(e => e.SharedWinningTokensCount)
            .ThenByDescending(e => e.SharedTokensCount)
            .Take(max)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<string>> GetWalletsInClustersAsync(int minSharedTokens, CancellationToken ct = default)
    {
        var fromA = _db.WalletCoBuyerEdges
            .Where(e => e.SharedTokensCount >= minSharedTokens)
            .Select(e => e.WalletA);
        var fromB = _db.WalletCoBuyerEdges
            .Where(e => e.SharedTokensCount >= minSharedTokens)
            .Select(e => e.WalletB);

        return await fromA.Union(fromB).Distinct().ToListAsync(ct);
    }
}
