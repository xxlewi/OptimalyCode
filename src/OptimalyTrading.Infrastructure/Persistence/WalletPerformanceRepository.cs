using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class WalletPerformanceRepository : IWalletPerformanceRepository
{
    private readonly TradingDbContext _db;

    public WalletPerformanceRepository(TradingDbContext db)
    {
        _db = db;
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.WalletPerformances.CountAsync(ct);

    public async Task<IReadOnlyDictionary<string, WalletPerformanceEntity>> GetMapAsync(CancellationToken ct = default)
    {
        var list = await _db.WalletPerformances.ToListAsync(ct);
        return list.ToDictionary(w => w.Address, w => w);
    }

    public Task<WalletPerformanceEntity?> GetByAddressAsync(string address, CancellationToken ct = default) =>
        _db.WalletPerformances.FirstOrDefaultAsync(w => w.Address == address, ct);

    public async Task<IReadOnlyList<WalletPerformanceEntity>> GetTopByScoreAsync(int max, CancellationToken ct = default) =>
        await _db.WalletPerformances
            .OrderByDescending(w => w.PerformanceScore)
            .ThenByDescending(w => w.WinRate)
            .Take(max)
            .ToListAsync(ct);

    public async Task UpsertBatchAsync(IEnumerable<WalletPerformanceEntity> entities, CancellationToken ct = default)
    {
        var addresses = entities.Select(e => e.Address).ToList();
        var existing = await _db.WalletPerformances
            .Where(w => addresses.Contains(w.Address))
            .ToDictionaryAsync(w => w.Address, w => w, ct);

        foreach (var e in entities)
        {
            if (existing.TryGetValue(e.Address, out var ent))
            {
                // UPDATE existing
                ent.LastComputedAtUtc = e.LastComputedAtUtc;
                ent.BuyTxCount = e.BuyTxCount;
                ent.SellTxCount = e.SellTxCount;
                ent.DistinctTokensBought = e.DistinctTokensBought;
                ent.TotalBuySolVolume = e.TotalBuySolVolume;
                ent.TotalSellSolVolume = e.TotalSellSolVolume;
                ent.EstimatedRealizedPnLSol = e.EstimatedRealizedPnLSol;
                ent.WinningBuysCount = e.WinningBuysCount;
                ent.LosingBuysCount = e.LosingBuysCount;
                ent.NeutralBuysCount = e.NeutralBuysCount;
                ent.WinRate = e.WinRate;
                ent.AvgHoldMinutes = e.AvgHoldMinutes;
                ent.FreshBcBuyPct = e.FreshBcBuyPct;
                ent.MatureBuyPct = e.MatureBuyPct;
                ent.MedianUtcHour = e.MedianUtcHour;
                ent.HourSpread = e.HourSpread;
                ent.BurstWindowsCount = e.BurstWindowsCount;
                ent.PerformanceScore = e.PerformanceScore;
            }
            else
            {
                _db.WalletPerformances.Add(e);
            }
        }
        await _db.SaveChangesAsync(ct);
    }
}
