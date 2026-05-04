using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

public class V4VelocityServiceFlowTests
{
    private const string Mint = "TestMint000000000000000000000000000000000000";

    private static V4VelocityService CreateService(TradeWindowMetrics m5, TradeWindowMetrics m1, int historicalChecks = 0) =>
        new V4VelocityService(
            new FakeTradeRepository(m5, m1),
            new FakeV4Repository(historicalChecks),
            new FakeSmartWalletRepo(),
            NullLogger<V4VelocityService>.Instance,
            Options.Create(new SolanaOptions()));

    [Fact]
    public async Task NoTrades_Score0_NoDataFlag()
    {
        var service = CreateService(
            m5: new TradeWindowMetrics(0, 0m, 0m, 0, 0, 100m, 0m, 0, false),
            m1: new TradeWindowMetrics(0, 0m, 0m, 0, 0, 100m, 0m, 0, false));

        var result = await service.CheckAsync(Mint);

        Assert.Equal(Mint, result.Mint);
        Assert.Equal(0, result.Score);
        Assert.True(result.Signal.HasFlag(V4Signal.NoData));
        Assert.Equal(0, result.TradeCount5m);
    }

    [Fact]
    public async Task StrongMomentum_HighScore()
    {
        // 5m: 100 trades, 50 SOL buy / 5 SOL sell (ratio 10), 30 buyers, 5 sellers
        // tpm = 20 (very active)
        // 1m: 30 trades, 30 SOL buy, 15 buyers
        // accel = 15 * 5 / 30 = 2.5 (>1.5 strong)
        // inflow = 30 * 5 / 50 = 3.0 (>2.0 strong)
        var service = CreateService(
            m5: new TradeWindowMetrics(100, 50m, 5m, 30, 5, 100m, 0m, 0, false),
            m1: new TradeWindowMetrics(30, 30m, 1m, 15, 1, 100m, 0m, 0, false));

        var result = await service.CheckAsync(Mint);

        Assert.Equal(100, result.TradeCount5m);
        Assert.Equal(10m, result.BuySellRatio5m);
        Assert.Equal(20m, result.TradesPerMinute5m);
        Assert.True(result.Score >= 8);
        Assert.True(result.Signal.HasFlag(V4Signal.ExtremeBuyingPressure));
        Assert.True(result.Signal.HasFlag(V4Signal.VeryActiveTrading));
        Assert.True(result.Signal.HasFlag(V4Signal.AcceleratingMomentum));
        Assert.True(result.Signal.HasFlag(V4Signal.AcceleratingInflow));
    }

    [Fact]
    public async Task SellingPressure_LowScore()
    {
        // ratio 0.2 (selling), tpm 0.5 (dying)
        var service = CreateService(
            m5: new TradeWindowMetrics(2, 1m, 5m, 1, 2, 100m, 0m, 0, false),
            m1: new TradeWindowMetrics(0, 0m, 0m, 0, 0, 100m, 0m, 0, false));

        var result = await service.CheckAsync(Mint);

        Assert.Equal(0.2m, result.BuySellRatio5m);
        Assert.True(result.Signal.HasFlag(V4Signal.SellingPressure));
        Assert.True(result.Signal.HasFlag(V4Signal.DyingTrading));
        Assert.Equal(0, result.Score); // clamped
    }

    [Fact]
    public async Task BuySellRatio_NoSells_Returns999()
    {
        // sell=0, buy>0 → ratio 999 (extreme buying)
        var service = CreateService(
            m5: new TradeWindowMetrics(10, 5m, 0m, 5, 0, 100m, 0m, 0, false),
            m1: new TradeWindowMetrics(2, 1m, 0m, 1, 0, 100m, 0m, 0, false));

        var result = await service.CheckAsync(Mint);

        Assert.Equal(999m, result.BuySellRatio5m);
        Assert.True(result.Signal.HasFlag(V4Signal.ExtremeBuyingPressure));
    }

    [Fact]
    public async Task ResultIncludesAllWindowMetrics()
    {
        var service = CreateService(
            m5: new TradeWindowMetrics(50, 25m, 10m, 20, 8, 100m, 0m, 0, false),
            m1: new TradeWindowMetrics(15, 8m, 2m, 7, 3, 100m, 0m, 0, false));

        var result = await service.CheckAsync(Mint);

        Assert.Equal(50, result.TradeCount5m);
        Assert.Equal(25m, result.BuySol5m);
        Assert.Equal(10m, result.SellSol5m);
        Assert.Equal(20, result.UniqueBuyers5m);
        Assert.Equal(8, result.UniqueSellers5m);
        Assert.True(result.DurationMs >= 0);
    }

    private sealed class FakeTradeRepository : ITokenTradeRepository
    {
        private readonly TradeWindowMetrics _m5;
        private readonly TradeWindowMetrics _m1;

        public FakeTradeRepository(TradeWindowMetrics m5, TradeWindowMetrics m1)
        {
            _m5 = m5;
            _m1 = m1;
        }

        public Task AddAsync(TokenTradeEntity entity, CancellationToken ct = default) => Task.CompletedTask;

        public Task<int> CountAsync(CancellationToken ct = default) => Task.FromResult(0);

        public Task<int> CountByMintSinceAsync(string mint, DateTime sinceUtc, CancellationToken ct = default) =>
            Task.FromResult(0);

        public Task<TradeWindowMetrics> GetWindowMetricsAsync(string mint, DateTime sinceUtc, CancellationToken ct = default)
        {
            // sinceUtc je now-1m nebo now-5m. Větší okno = m5, menší = m1.
            var diff = DateTime.UtcNow - sinceUtc;
            return Task.FromResult(diff.TotalMinutes > 3 ? _m5 : _m1);
        }

        public Task<IReadOnlyList<string>> GetDistinctBuyersAsync(string mint, DateTime sinceUtc, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<string>>(new List<string>());
    }

    private sealed class FakeSmartWalletRepo : OptimalyTrading.Application.Interfaces.ISmartWalletRepository
    {
        public Task<IReadOnlyDictionary<string, OptimalyTrading.Domain.Entities.SmartWalletEntity>> GetActiveMapAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyDictionary<string, OptimalyTrading.Domain.Entities.SmartWalletEntity>>(
                new Dictionary<string, OptimalyTrading.Domain.Entities.SmartWalletEntity>());
        public Task<int> CountAsync(CancellationToken ct = default) => Task.FromResult(0);
        public Task AddAsync(OptimalyTrading.Domain.Entities.SmartWalletEntity entity, CancellationToken ct = default) => Task.CompletedTask;
        public Task UpdateLastSeenAsync(string address, DateTime seenAtUtc, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeV4Repository : IV4VelocityRepository
    {
        private readonly int _historicalChecks;

        public FakeV4Repository(int historicalChecks) => _historicalChecks = historicalChecks;

        public Task AddAsync(V4VelocityCheckEntity entity, CancellationToken ct = default) => Task.CompletedTask;
        public Task<int> CountAsync(CancellationToken ct = default) => Task.FromResult(0);
        public Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default) => Task.FromResult(0);
        public Task<int> CountByScoreSinceAsync(DateTime sinceUtc, int minScore, CancellationToken ct = default) => Task.FromResult(0);
        public Task<IReadOnlyList<V4VelocityCheckEntity>> GetRecentAsync(int max, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<V4VelocityCheckEntity>>(new List<V4VelocityCheckEntity>());
        public Task<(int Low, int Mid, int High)> GetScoreBucketsAsync(int sinceHours, CancellationToken ct = default) =>
            Task.FromResult((0, 0, 0));
        public Task<int> CountChecksWithDataSinceAsync(string mint, DateTime sinceUtc, CancellationToken ct = default) =>
            Task.FromResult(_historicalChecks);
        public Task<IReadOnlyList<V4AccuracyRow>> GetAccuracyReportAsync(int sinceHours, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<V4AccuracyRow>>(new List<V4AccuracyRow>());
        // (V5 fakes are not in V4 test file — V5 tests have their own fakes if needed)
    }
}
