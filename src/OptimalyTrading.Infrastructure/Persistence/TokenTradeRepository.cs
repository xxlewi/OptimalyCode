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
        var trades = await _db.TokenTrades
            .Where(t => t.Mint == mint && t.ReceivedAtUtc >= sinceUtc)
            .OrderByDescending(t => t.ReceivedAtUtc)
            .Select(t => new { t.TxType, t.SolAmount, t.TraderPublicKey, t.MarketCapSol, t.ReceivedAtUtc })
            .ToListAsync(ct);

        if (trades.Count == 0)
            return new TradeWindowMetrics(0, 0m, 0m, 0, 0, 0m, 0m, 0, false);

        var buys = trades.Where(t => t.TxType == "buy").ToList();
        var sells = trades.Where(t => t.TxType == "sell").ToList();
        var latestMc = trades[0].MarketCapSol;

        // Phase 4 doc-compliant metrics:
        var avgBuySize = buys.Count > 0 ? buys.Average(t => t.SolAmount) : 0m;
        var bigTrades = buys.Count(t => t.SolAmount > 0.5m);

        // Wash trading detection — 3 signals, threshold ≥ 2:
        int washSignals = 0;
        // Signal 1: same wallet buy+sell within window (round-trip pattern)
        var roundTripWallets = buys.Select(t => t.TraderPublicKey)
            .Intersect(sells.Select(t => t.TraderPublicKey)).Count();
        if (roundTripWallets >= 5) washSignals++;
        // Signal 2: identical amounts dominate (>40% identical)
        if (trades.Count >= 5)
        {
            var dominantAmount = trades.GroupBy(t => Math.Round(t.SolAmount, 4))
                .Max(g => g.Count());
            if (dominantAmount > trades.Count * 0.4) washSignals++;
        }
        // Signal 3: dust trades dominate (>50% trades < 0.01 SOL)
        var dustCount = trades.Count(t => t.SolAmount < 0.01m);
        if (trades.Count >= 5 && dustCount > trades.Count * 0.5) washSignals++;

        var washDetected = washSignals >= 2;

        return new TradeWindowMetrics(
            TradeCount: trades.Count,
            BuySol: buys.Sum(t => t.SolAmount),
            SellSol: sells.Sum(t => t.SolAmount),
            UniqueBuyers: buys.Select(t => t.TraderPublicKey).Distinct().Count(),
            UniqueSellers: sells.Select(t => t.TraderPublicKey).Distinct().Count(),
            LatestMarketCapSol: latestMc,
            AvgBuyTradeSizeSol: Math.Round(avgBuySize, 4),
            BigTradesCount: bigTrades,
            WashTradingDetected: washDetected
        );
    }

    public async Task<IReadOnlyList<string>> GetDistinctBuyersAsync(string mint, DateTime sinceUtc, CancellationToken ct = default) =>
        await _db.TokenTrades
            .Where(t => t.Mint == mint && t.ReceivedAtUtc >= sinceUtc && t.TxType == "buy")
            .Select(t => t.TraderPublicKey)
            .Distinct()
            .ToListAsync(ct);

    public async Task<decimal> GetLatestMcInRangeAsync(string mint, DateTime fromUtc, DateTime untilUtc, CancellationToken ct = default) =>
        await _db.TokenTrades
            .Where(t => t.Mint == mint && t.ReceivedAtUtc >= fromUtc && t.ReceivedAtUtc <= untilUtc && t.MarketCapSol > 0m)
            .OrderByDescending(t => t.ReceivedAtUtc)
            .Select(t => (decimal?)t.MarketCapSol)
            .FirstOrDefaultAsync(ct) ?? 0m;

    public async Task<decimal> GetLastKnownMcAsync(string mint, CancellationToken ct = default) =>
        await _db.TokenTrades
            .Where(t => t.Mint == mint && t.MarketCapSol > 0m)
            .OrderByDescending(t => t.ReceivedAtUtc)
            .Select(t => (decimal?)t.MarketCapSol)
            .FirstOrDefaultAsync(ct) ?? 0m;
}
