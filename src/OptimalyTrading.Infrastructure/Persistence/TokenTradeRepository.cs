using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class TokenTradeRepository : ITokenTradeRepository
{
    private readonly TradingDbContext _db;

    public TokenTradeRepository(TradingDbContext db)
    {
        _db = db;
    }

    /// <summary>Insert s ON CONFLICT DO NOTHING (idempotent dle Signature).</summary>
    public async Task AddAsync(TokenTradeEntity entity, CancellationToken ct = default)
    {
        const string sql = """
            INSERT INTO token_trades
                ("ReceivedAtUtc", "Mint", "Signature", "TraderPublicKey", "TxType",
                 "SolAmount", "TokenAmount", "NewTokenBalance",
                 "VSolInBondingCurve", "VTokensInBondingCurve", "MarketCapSol",
                 "Pool", "RawJson", "SchemaVersion")
            VALUES
                ({0}, {1}, {2}, {3}, {4},
                 {5}, {6}, {7},
                 {8}, {9}, {10},
                 {11}, {12}::jsonb, {13})
            ON CONFLICT ("Signature", "ReceivedAtUtc") DO NOTHING;
            """;

        await _db.Database.ExecuteSqlRawAsync(sql, new object[]
        {
            entity.ReceivedAtUtc, entity.Mint, entity.Signature, entity.TraderPublicKey, entity.TxType,
            entity.SolAmount, entity.TokenAmount, entity.NewTokenBalance,
            entity.VSolInBondingCurve, entity.VTokensInBondingCurve, entity.MarketCapSol,
            entity.Pool, entity.RawJson, entity.SchemaVersion
        }, ct);
    }

    public Task<int> CountAsync(CancellationToken ct = default) =>
        _db.TokenTrades.CountAsync(ct);

    public Task<int> CountByMintSinceAsync(string mint, DateTime sinceUtc, CancellationToken ct = default) =>
        _db.TokenTrades.CountAsync(x => x.Mint == mint && x.ReceivedAtUtc >= sinceUtc, ct);

    public async Task<TradeWindowMetrics> GetWindowMetricsAsync(string mint, DateTime sinceUtc, CancellationToken ct = default)
    {
        // Single fetch — TradeCount window aggregate + per-trade detail pro txType/owner/MC.
        var trades = await _db.TokenTrades
            .Where(t => t.Mint == mint && t.ReceivedAtUtc >= sinceUtc)
            .OrderByDescending(t => t.ReceivedAtUtc)
            .Select(t => new { t.TxType, t.SolAmount, t.TraderPublicKey, t.MarketCapSol, t.ReceivedAtUtc })
            .ToListAsync(ct);

        if (trades.Count == 0) return new TradeWindowMetrics(0, 0m, 0m, 0, 0, 0m);

        var buys = trades.Where(t => t.TxType == "buy").ToList();
        var sells = trades.Where(t => t.TxType == "sell").ToList();
        // Latest MC = first item (descending order)
        var latestMc = trades[0].MarketCapSol;

        return new TradeWindowMetrics(
            TradeCount: trades.Count,
            BuySol: buys.Sum(t => t.SolAmount),
            SellSol: sells.Sum(t => t.SolAmount),
            UniqueBuyers: buys.Select(t => t.TraderPublicKey).Distinct().Count(),
            UniqueSellers: sells.Select(t => t.TraderPublicKey).Distinct().Count(),
            LatestMarketCapSol: latestMc
        );
    }

    public async Task<IReadOnlyList<string>> GetDistinctBuyersAsync(string mint, DateTime sinceUtc, CancellationToken ct = default) =>
        await _db.TokenTrades
            .Where(t => t.Mint == mint && t.ReceivedAtUtc >= sinceUtc && t.TxType == "buy")
            .Select(t => t.TraderPublicKey)
            .Distinct()
            .ToListAsync(ct);
}
