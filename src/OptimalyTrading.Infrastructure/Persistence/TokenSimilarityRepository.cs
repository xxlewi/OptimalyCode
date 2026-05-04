using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class TokenSimilarityRepository : ITokenSimilarityRepository
{
    private readonly TradingDbContext _db;

    public TokenSimilarityRepository(TradingDbContext db)
    {
        _db = db;
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.TokenSimilarityEdges.CountAsync(ct);

    public async Task UpsertBatchAsync(IEnumerable<TokenSimilarityEdgeEntity> edges, CancellationToken ct = default)
    {
        var pairList = edges.Select(e => new { e.TokenA, e.TokenB }).ToList();
        var existing = await _db.TokenSimilarityEdges
            .Where(e => pairList.Select(p => p.TokenA).Contains(e.TokenA)
                     && pairList.Select(p => p.TokenB).Contains(e.TokenB))
            .ToListAsync(ct);

        var existingMap = existing.ToDictionary(e => (e.TokenA, e.TokenB));

        foreach (var edge in edges)
        {
            if (existingMap.TryGetValue((edge.TokenA, edge.TokenB), out var ent))
            {
                ent.SharedBuyersCount = edge.SharedBuyersCount;
                ent.UnionBuyersCount = edge.UnionBuyersCount;
                ent.JaccardSimilarity = edge.JaccardSimilarity;
                ent.TokenAOutcome = edge.TokenAOutcome;
                ent.TokenBOutcome = edge.TokenBOutcome;
                ent.LastUpdatedAtUtc = edge.LastUpdatedAtUtc;
            }
            else
            {
                _db.TokenSimilarityEdges.Add(edge);
            }
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<TokenSimilarityEdgeEntity>> GetSimilarAsync(string mint, int max, CancellationToken ct = default) =>
        await _db.TokenSimilarityEdges
            .Where(e => e.TokenA == mint || e.TokenB == mint)
            .OrderByDescending(e => e.JaccardSimilarity)
            .ThenByDescending(e => e.SharedBuyersCount)
            .Take(max)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<TokenSimilarityEdgeEntity>> GetPumpRelatedAsync(int max, CancellationToken ct = default) =>
        await _db.TokenSimilarityEdges
            .Where(e => e.TokenAOutcome == 1 || e.TokenBOutcome == 1)  // Pump
            .OrderByDescending(e => e.JaccardSimilarity)
            .Take(max)
            .ToListAsync(ct);
}
