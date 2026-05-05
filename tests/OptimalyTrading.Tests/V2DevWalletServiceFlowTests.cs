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

        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance,
            Microsoft.Extensions.Options.Options.Create(new SolanaOptions()));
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
        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance,
            Microsoft.Extensions.Options.Options.Create(new SolanaOptions()));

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
        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance,
            Microsoft.Extensions.Options.Options.Create(new SolanaOptions()));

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
        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance,
            Microsoft.Extensions.Options.Options.Create(new SolanaOptions()));

        var result = await service.CheckAsync(Mint, DevWallet);

        Assert.True(result.FailReasons.HasFlag(V2FailReason.SignaturesRpcUnavailable));
        Assert.True(result.FailReasons.HasFlag(V2FailReason.BalanceRpcUnavailable));
        Assert.True(result.FailReasons.HasFlag(V2FailReason.BurstCreatorMild));
        // Sprint 2.6 Bug #1 fix: balance RPC fail → NEpenalizujeme drained (score guard).
        // 10 - 1 (mild burst) = 9. Bez guardu by bylo 8 (false drained).
        Assert.Equal(9, result.Score);
        Assert.False(result.FailReasons.HasFlag(V2FailReason.DrainedWallet)); // explicit guard
        Assert.Equal(0, cache.CurrentSize);
    }

    [Fact]
    public async Task BalanceRpcFail_DoesNotTriggerFalseDrainedFlag()
    {
        // Sprint 2.6 Bug #1: pri BalanceRpcUnavailable solBalance=0 default,
        // ale NESMI signalizovat DrainedWallet (false flag pro RPC outage).
        var query = new FakeWalletQuery(SuccessSignatures(5, 90), balance: null);
        var cache = new DevWalletCache();
        var eventRepo = new FakeEventRepo(0);
        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance,
            Microsoft.Extensions.Options.Options.Create(new SolanaOptions()));

        var result = await service.CheckAsync(Mint, DevWallet);

        Assert.True(result.FailReasons.HasFlag(V2FailReason.BalanceRpcUnavailable));
        Assert.False(result.FailReasons.HasFlag(V2FailReason.DrainedWallet));
        // 10 + 1 (age >60) = 11 → clamp 10. (žádný balance bonus/penalty)
        Assert.Equal(10, result.Score);
    }

    [Fact]
    public async Task SignaturesAtLimit_TriggersWalletDataIncomplete_NoAgePenalty()
    {
        // Sprint 2.6 Bug #2: pokud RPC vrati 1000 sigs (limit), age je nepresny —
        // skutecny wallet muze mit 5000 lifetime tx ale 1000 nejnovejsich vyhlizi mlade.
        // NESMIME aplikovat YoungWallet/BrandNew penalty.
        var sigsAtLimit = SuccessSignatures(1000, oldestDaysAgo: 2); // young looking ale incomplete
        var query = new FakeWalletQuery(sigsAtLimit, 1_000_000_000UL);
        var cache = new DevWalletCache();
        var eventRepo = new FakeEventRepo(0);
        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance,
            Microsoft.Extensions.Options.Options.Create(new SolanaOptions()));

        var result = await service.CheckAsync(Mint, DevWallet);

        Assert.True(result.FailReasons.HasFlag(V2FailReason.WalletDataIncomplete));
        Assert.False(result.FailReasons.HasFlag(V2FailReason.YoungWallet));
        Assert.False(result.FailReasons.HasFlag(V2FailReason.BrandNewWallet));
        // SerialExtreme penalty (>50) zustava: 10 - 5 = 5. Zadny age penalty.
        Assert.True(result.FailReasons.HasFlag(V2FailReason.SerialCreatorExtreme));
        Assert.Equal(5, result.Score);
    }

    [Fact]
    public async Task ConcurrentCallsForSameWallet_OnlyOneRpcCall()
    {
        // Sprint 2.6 #3: per-wallet SemaphoreSlim — 4 paralelni Tasky pro stejny wallet
        // nesmi vse drama udelat 4× RPC.
        var query = new FakeWalletQuery(SuccessSignatures(5, 90), 5_000_000_000UL, simulateDelayMs: 100);
        var cache = new DevWalletCache();
        var eventRepo = new FakeEventRepo(0);
        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance,
            Microsoft.Extensions.Options.Options.Create(new SolanaOptions()));

        var tasks = Enumerable.Range(0, 4)
            .Select(i => service.CheckAsync($"Mint{i}", DevWallet))
            .ToArray();
        await Task.WhenAll(tasks);

        // Prvni worker udela RPC, ostatni 3 najdou data v cache po lock release.
        Assert.Equal(1, query.SignaturesCalls);
        Assert.Equal(1, query.BalanceCalls);
    }

    [Fact]
    public async Task SerialRugger_DetectedFromRpcSignatures()
    {
        var query = new FakeWalletQuery(SuccessSignatures(75, 5), 50_000_000UL); // young, drained
        var cache = new DevWalletCache();
        var eventRepo = new FakeEventRepo(recent24h: 8);
        var service = new V2DevWalletService(query, cache, eventRepo, NullLogger<V2DevWalletService>.Instance,
            Microsoft.Extensions.Options.Options.Create(new SolanaOptions()));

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

    /// <summary>Mock ISolanaWalletQuery — pouze 2 metody, volitelne s delay pro race testy.</summary>
    private sealed class FakeWalletQuery : ISolanaWalletQuery
    {
        private readonly List<WalletSignature>? _sigs;
        private readonly ulong? _balance;
        private readonly int _delayMs;
        private int _signaturesCalls;
        private int _balanceCalls;

        public int SignaturesCalls => _signaturesCalls;
        public int BalanceCalls => _balanceCalls;

        public FakeWalletQuery(List<WalletSignature>? sigs, ulong? balance, int simulateDelayMs = 0)
        {
            _sigs = sigs;
            _balance = balance;
            _delayMs = simulateDelayMs;
        }

        public void ResetCounters() { _signaturesCalls = 0; _balanceCalls = 0; }

        public async Task<IReadOnlyList<WalletSignature>?> GetSignaturesAsync(string address, int limit, CancellationToken ct = default)
        {
            Interlocked.Increment(ref _signaturesCalls);
            if (_delayMs > 0) await Task.Delay(_delayMs, ct);
            return _sigs;
        }

        public async Task<ulong?> GetBalanceLamportsAsync(string address, CancellationToken ct = default)
        {
            Interlocked.Increment(ref _balanceCalls);
            if (_delayMs > 0) await Task.Delay(_delayMs, ct);
            return _balance;
        }

        public Task<WalletFunderInfo?> GetFunderAsync(string wallet, CancellationToken ct = default) =>
            Task.FromResult<WalletFunderInfo?>(null);
    }

    private sealed class FakeEventRepo : IPumpPortalEventRepository
    {
        private readonly int _recent24h;
        public FakeEventRepo(int recent24h) => _recent24h = recent24h;
        public Task AddAsync(PumpPortalCreateEventEntity entity, CancellationToken ct = default) => Task.CompletedTask;
        public Task<int> CountAsync(CancellationToken ct = default) => Task.FromResult(0);
        public Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default) => Task.FromResult(0);
        public Task<int> CountByDevWalletSinceAsync(string devWallet, DateTime sinceUtc, CancellationToken ct = default) => Task.FromResult(_recent24h);
        public Task<(int PastTokensCount, int PumpCount, decimal AvgPeakMultiplier)> GetDevHistoryAsync(string devWallet, string excludeMint, CancellationToken ct = default) =>
            Task.FromResult<(int, int, decimal)>((0, 0, 0m));
    }
}
