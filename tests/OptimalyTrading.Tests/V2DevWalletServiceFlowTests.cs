using Microsoft.Extensions.Logging.Abstractions;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

/// <summary>
/// Integration tests pro V2DevWalletService — ověřuje cache chování,
/// partial RPC failure handling, a kombinaci s DB count.
/// Mock přes ISolanaWalletQuery (úzký adapter, ne celý IRpcClient).
/// </summary>
public class V2DevWalletServiceFlowTests
{
    private const string Mint = "TestMint000000000000000000000000000000000000";
    private const string DevWallet = "TestDev0000000000000000000000000000000000000";

    [Fact]
    public async Task FullSuccess_ProducesScoreAndCaches()
    {
        var query = new FakeWalletQuery(SuccessSignatures(5, 90), 5_000_000_000UL);
        var cache = new DevWalletCache();
        var eventRepo = new FakeEventRepo(0);

        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance);
        var result = await service.CheckAsync(Mint, DevWallet);

        Assert.Equal(5, result.TotalTokensCount);
        Assert.True(result.WalletAgeDays >= 89 && result.WalletAgeDays <= 91);
        Assert.Equal(5m, result.SolBalance);
        Assert.True(result.Score >= 9, $"score should be >=9, got {result.Score}");
        Assert.Equal(V2FailReason.None, result.FailReasons);
        Assert.Equal(0, cache.Hits);
        Assert.Equal(1, cache.Misses);
    }

    [Fact]
    public async Task SecondCallSameWallet_HitsCache_NoRpcCall()
    {
        var query = new FakeWalletQuery(SuccessSignatures(5, 90), 5_000_000_000UL);
        var cache = new DevWalletCache();
        var eventRepo = new FakeEventRepo(0);
        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance);

        await service.CheckAsync(Mint, DevWallet);
        query.ResetCounters();
        var result2 = await service.CheckAsync("DifferentMint", DevWallet);

        Assert.Equal(0, query.SignaturesCalls);
        Assert.Equal(0, query.BalanceCalls);
        Assert.Equal(5, result2.TotalTokensCount);
        Assert.Equal(1, cache.Hits);
    }

    [Fact]
    public async Task PartialFailure_SigsRpcFails_NotCached()
    {
        // sigs RPC fails, balance OK — NESMÍ se cache (jinak by 0/-1 zůstalo 30 min).
        var query = new FakeWalletQuery(sigs: null, balance: 2_000_000_000UL);
        var cache = new DevWalletCache();
        var eventRepo = new FakeEventRepo(0);
        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance);

        var result = await service.CheckAsync(Mint, DevWallet);

        Assert.Equal(0, result.TotalTokensCount);
        Assert.Equal(-1, result.WalletAgeDays); // sentinel
        Assert.True(result.FailReasons.HasFlag(V2FailReason.SignaturesRpcUnavailable));
        Assert.Equal(0, cache.CurrentSize);
    }

    [Fact]
    public async Task BothRpcFail_NotCached_ScorePenalizedOnlyByDbBurst()
    {
        var query = new FakeWalletQuery(sigs: null, balance: null);
        var cache = new DevWalletCache();
        var eventRepo = new FakeEventRepo(recent24h: 4);
        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance);

        var result = await service.CheckAsync(Mint, DevWallet);

        Assert.True(result.FailReasons.HasFlag(V2FailReason.SignaturesRpcUnavailable));
        Assert.True(result.FailReasons.HasFlag(V2FailReason.BalanceRpcUnavailable));
        Assert.True(result.FailReasons.HasFlag(V2FailReason.BurstCreatorMild));
        // 10 - 1 (mild burst) - 1 (drained, balance=0 default kdyz RPC fail) = 8.
        // Drained penalty pri balance fail je known limitation (FailReasons jasne ukazuje proc).
        Assert.Equal(8, result.Score);
        Assert.Equal(0, cache.CurrentSize);
    }

    [Fact]
    public async Task SerialRugger_DetectedFromRpcSignatures()
    {
        var query = new FakeWalletQuery(SuccessSignatures(75, 5), 50_000_000UL); // young, drained
        var cache = new DevWalletCache();
        var eventRepo = new FakeEventRepo(recent24h: 8);
        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance);

        var result = await service.CheckAsync(Mint, DevWallet);

        Assert.True(result.FailReasons.HasFlag(V2FailReason.SerialCreatorExtreme));
        Assert.True(result.FailReasons.HasFlag(V2FailReason.BurstCreatorExtreme));
        Assert.True(result.FailReasons.HasFlag(V2FailReason.YoungWallet));
        Assert.True(result.FailReasons.HasFlag(V2FailReason.DrainedWallet));
        // 10 -5 -3 -1 -1 = 0
        Assert.Equal(0, result.Score);
    }

    private static List<WalletSignature> SuccessSignatures(int count, int oldestDaysAgo)
    {
        var now = DateTimeOffset.UtcNow;
        return Enumerable.Range(0, count).Select(i =>
            new WalletSignature($"sig{i:D6}", now.AddDays(-oldestDaysAgo + i * 0.01).ToUnixTimeSeconds())
        ).ToList();
    }

    /// <summary>Mock ISolanaWalletQuery — pouze 2 metody.</summary>
    private sealed class FakeWalletQuery : ISolanaWalletQuery
    {
        private readonly List<WalletSignature>? _sigs;
        private readonly ulong? _balance;
        public int SignaturesCalls;
        public int BalanceCalls;

        public FakeWalletQuery(List<WalletSignature>? sigs, ulong? balance)
        {
            _sigs = sigs;
            _balance = balance;
        }

        public void ResetCounters() { SignaturesCalls = 0; BalanceCalls = 0; }

        public Task<IReadOnlyList<WalletSignature>?> GetSignaturesAsync(string address, int limit, CancellationToken ct = default)
        {
            SignaturesCalls++;
            return Task.FromResult<IReadOnlyList<WalletSignature>?>(_sigs);
        }

        public Task<ulong?> GetBalanceLamportsAsync(string address, CancellationToken ct = default)
        {
            BalanceCalls++;
            return Task.FromResult(_balance);
        }
    }

    private sealed class FakeEventRepo : IPumpPortalEventRepository
    {
        private readonly int _recent24h;
        public FakeEventRepo(int recent24h) => _recent24h = recent24h;
        public Task AddAsync(PumpPortalCreateEventEntity entity, CancellationToken ct = default) => Task.CompletedTask;
        public Task<int> CountAsync(CancellationToken ct = default) => Task.FromResult(0);
        public Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default) => Task.FromResult(0);
        public Task<int> CountByDevWalletSinceAsync(string devWallet, DateTime sinceUtc, CancellationToken ct = default) => Task.FromResult(_recent24h);
    }
}
