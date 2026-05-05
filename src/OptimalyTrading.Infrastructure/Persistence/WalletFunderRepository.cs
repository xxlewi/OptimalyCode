using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class WalletFunderRepository : IWalletFunderRepository
{
    private readonly TradingDbContext _db;

    public WalletFunderRepository(TradingDbContext db)
    {
        _db = db;
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.WalletFunderEdges.CountAsync(ct);

    public async Task<IReadOnlyList<string>> GetUntrackedWalletsAsync(IReadOnlyList<string> candidates, CancellationToken ct = default)
    {
        var tracked = await _db.WalletFunderEdges
            .Where(e => candidates.Contains(e.FundedWallet))
            .Select(e => e.FundedWallet)
            .ToListAsync(ct);
        var trackedSet = tracked.ToHashSet();
        return candidates.Where(c => !trackedSet.Contains(c)).ToList();
    }

    public async Task UpsertAsync(WalletFunderEdgeEntity edge, CancellationToken ct = default)
    {
        var existing = await _db.WalletFunderEdges
            .FirstOrDefaultAsync(e => e.FundedWallet == edge.FundedWallet, ct);
        if (existing != null)
        {
            existing.FunderWallet = edge.FunderWallet;
            existing.AmountSol = edge.AmountSol;
            existing.FundedAtSlot = edge.FundedAtSlot;
            existing.FundedAtUtc = edge.FundedAtUtc;
            existing.DiscoveredAtUtc = edge.DiscoveredAtUtc;
            existing.Error = edge.Error;
        }
        else
        {
            _db.WalletFunderEdges.Add(edge);
        }
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyDictionary<string, int>> DetectRugRingFundersAsync(int minRingSize, CancellationToken ct = default)
    {
        // Group funded edges by FunderWallet, count Developer recipients.
        var devCategory = (int)SmartWalletCategory.Developer;
        var query =
            from edge in _db.WalletFunderEdges
            join sw in _db.SmartWallets on edge.FundedWallet equals sw.Address
            where sw.Category == devCategory && sw.IsActive && edge.Error == null
            group edge by edge.FunderWallet into grp
            where grp.Count() >= minRingSize
            select new { Funder = grp.Key, Count = grp.Count() };

        var result = await query.ToDictionaryAsync(x => x.Funder, x => x.Count, ct);
        return result;
    }

    public Task<WalletFunderEdgeEntity?> GetFunderForAsync(string wallet, CancellationToken ct = default) =>
        _db.WalletFunderEdges.FirstOrDefaultAsync(e => e.FundedWallet == wallet, ct);

    public async Task<IReadOnlyDictionary<string, string>> GetFundersForAsync(IReadOnlyList<string> wallets, CancellationToken ct = default)
    {
        if (wallets.Count == 0) return new Dictionary<string, string>();
        var rows = await _db.WalletFunderEdges
            .Where(e => wallets.Contains(e.FundedWallet) && e.Error == null && !string.IsNullOrEmpty(e.FunderWallet))
            .Select(e => new { e.FundedWallet, e.FunderWallet })
            .ToListAsync(ct);
        return rows.ToDictionary(r => r.FundedWallet, r => r.FunderWallet);
    }
}
