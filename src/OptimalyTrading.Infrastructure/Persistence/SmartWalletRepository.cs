using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class SmartWalletRepository : ISmartWalletRepository
{
    private readonly TradingDbContext _db;

    public SmartWalletRepository(TradingDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyDictionary<string, SmartWalletEntity>> GetActiveMapAsync(CancellationToken ct = default)
    {
        var list = await _db.SmartWallets
            .Where(w => w.IsActive)
            .ToListAsync(ct);
        return list.ToDictionary(w => w.Address, w => w);
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.SmartWallets.CountAsync(w => w.IsActive, ct);

    public async Task AddAsync(SmartWalletEntity entity, CancellationToken ct = default)
    {
        _db.SmartWallets.Add(entity);
        await _db.SaveChangesAsync(ct);
    }

    public async Task UpdateLastSeenAsync(string address, DateTime seenAtUtc, CancellationToken ct = default)
    {
        // Idempotent UPDATE — pokud address neexistuje, no-op.
        await _db.SmartWallets
            .Where(w => w.Address == address)
            .ExecuteUpdateAsync(s => s.SetProperty(w => w.LastSeenAtUtc, seenAtUtc), ct);
    }
}
