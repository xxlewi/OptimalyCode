using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class PumpPortalEventRepository : IPumpPortalEventRepository
{
    private readonly TradingDbContext _db;

    public PumpPortalEventRepository(TradingDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Insert s ON CONFLICT DO NOTHING. Pokud signature už existuje (např. po reconnectu),
    /// silently ignore — žádný exception spam v logu.
    /// </summary>
    public async Task AddAsync(PumpPortalCreateEventEntity entity, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO pump_portal_create_events
                ("ReceivedAtUtc", "Signature", "Mint", "TraderPublicKey", "TxType",
                 "InitialBuy", "SolAmount", "BondingCurveKey",
                 "VTokensInBondingCurve", "VSolInBondingCurve", "MarketCapSol",
                 "Name", "Symbol", "Uri", "IsMayhemMode", "Pool", "RawJson", "SchemaVersion")
            VALUES
                ({0}, {1}, {2}, {3}, {4},
                 {5}, {6}, {7},
                 {8}, {9}, {10},
                 {11}, {12}, {13}, {14}, {15}, {16}::jsonb, {17})
            ON CONFLICT ("Signature", "ReceivedAtUtc") DO NOTHING;
            """;

        await _db.Database.ExecuteSqlRawAsync(sql, new object[]
        {
            entity.ReceivedAtUtc, entity.Signature, entity.Mint, entity.TraderPublicKey, entity.TxType,
            entity.InitialBuy, entity.SolAmount, entity.BondingCurveKey,
            entity.VTokensInBondingCurve, entity.VSolInBondingCurve, entity.MarketCapSol,
            entity.Name, entity.Symbol, entity.Uri, entity.IsMayhemMode, entity.Pool, entity.RawJson, entity.SchemaVersion
        }, ct);
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.PumpPortalCreateEvents.CountAsync(ct);

    public Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default) =>
        _db.PumpPortalCreateEvents.CountAsync(e => e.ReceivedAtUtc >= sinceUtc, ct);

    public Task<int> CountByDevWalletSinceAsync(string devWallet, DateTime sinceUtc, CancellationToken ct = default) =>
        _db.PumpPortalCreateEvents.CountAsync(e => e.TraderPublicKey == devWallet && e.ReceivedAtUtc >= sinceUtc, ct);
}
