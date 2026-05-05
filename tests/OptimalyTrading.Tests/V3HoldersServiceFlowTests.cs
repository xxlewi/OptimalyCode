using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

public class V3HoldersServiceFlowTests
{
    private const string Mint = "TestMint000000000000000000000000000000000000";
    private const string DevWallet = "TestDev0000000000000000000000000000000000000";
    private const string BcKey = "TestBC0000000000000000000000000000000000000";

    private static V3HoldersService CreateService(IReadOnlyList<TokenHolder>? holders, TokenSupplyInfo? supply) =>
        new V3HoldersService(
            new FakeHoldersQuery(holders, supply),
            new MintHoldersCache(),
            new FakeSmartWalletRepository(),
            new FakeFunderRepository(),
            NullLogger<V3HoldersService>.Instance,
            Options.Create(new SolanaOptions()));

    [Fact]
    public async Task FreshPumpFunToken_BondingCurveDominates_LowScore()
    {
        // Fresh token: BC drží 95%, dev má 1%, ostatní rozprostřeno → BondingCurveStuck = -2
        var holders = new List<TokenHolder>
        {
            new(BcKey, BcKey, 950_000_000m),     // 95% supply
            new(DevWallet, DevWallet, 10_000_000m), // 1%
            new("holder1", "holder1", 5_000_000m),
            new("holder2", "holder2", 5_000_000m),
        };
        var supply = new TokenSupplyInfo(1_000_000_000m, 6);

        var service = CreateService(holders, supply);
        var result = await service.CheckAsync(Mint, DevWallet, BcKey);

        Assert.True(result.BondingCurvePct > 90m);
        Assert.True(result.FailReasons.HasFlag(V3FailReason.BondingCurveStuck));
        // Sprint 3.5: BC > 50% = fresh phase → top10/whale penalty NEAPLIKUJE.
        // 10 - 2 (BC stuck) = 8 (no top10 bonus ani penalty pri fresh).
        // Pokud organic top10 < goodPct (20%), bonus se taky neaplikuje pri fresh phase.
        Assert.Equal(8, result.Score);
        Assert.False(result.FailReasons.HasFlag(V3FailReason.Top10ConcentrationExtreme));
    }

    [Fact]
    public async Task DevDumpRisk_HighScorePenalty()
    {
        // Dev drží 25% supply → DevHoldingHigh penalty
        var holders = new List<TokenHolder>
        {
            new(DevWallet, DevWallet, 250_000_000m), // 25% — extreme dump risk
            new(BcKey, BcKey, 400_000_000m),
            new("holder1", "holder1", 100_000_000m),
            new("holder2", "holder2", 50_000_000m),
        };
        var supply = new TokenSupplyInfo(1_000_000_000m, 6);

        var service = CreateService(holders, supply);
        var result = await service.CheckAsync(Mint, DevWallet, BcKey);

        Assert.True(result.DevHoldingPct >= 20m);
        Assert.True(result.FailReasons.HasFlag(V3FailReason.DevHoldingHigh));
    }

    [Fact]
    public async Task HoldersRpcFails_GuardsScore()
    {
        var service = CreateService(holders: null, supply: new TokenSupplyInfo(1_000_000_000m, 6));
        var result = await service.CheckAsync(Mint, DevWallet, BcKey);

        Assert.True(result.FailReasons.HasFlag(V3FailReason.HoldersRpcUnavailable));
        // Žádné penalty z koncentrace pri RPC fail
        Assert.False(result.FailReasons.HasFlag(V3FailReason.Top10ConcentrationExtreme));
        Assert.Equal(10, result.Score); // base, no penalty
    }

    [Fact]
    public async Task SupplyZeroOrFails_NoCalculation()
    {
        var holders = new List<TokenHolder> { new("a", "a", 100m) };
        var service = CreateService(holders, new TokenSupplyInfo(UiAmount: 0m, Decimals: 6));
        var result = await service.CheckAsync(Mint, DevWallet, BcKey);

        Assert.True(result.FailReasons.HasFlag(V3FailReason.SupplyRpcUnavailable));
        Assert.Equal(0m, result.Top10ConcentrationPct);
    }

    /// <summary>Mock ISolanaHoldersQuery.</summary>
    private sealed class FakeHoldersQuery : ISolanaHoldersQuery
    {
        private readonly IReadOnlyList<TokenHolder>? _holders;
        private readonly TokenSupplyInfo? _supply;

        public FakeHoldersQuery(IReadOnlyList<TokenHolder>? holders, TokenSupplyInfo? supply)
        {
            _holders = holders;
            _supply = supply;
        }

        public Task<IReadOnlyList<TokenHolder>?> GetLargestHoldersAsync(string mint, CancellationToken ct = default) =>
            Task.FromResult(_holders);

        public Task<TokenSupplyInfo?> GetSupplyAsync(string mint, CancellationToken ct = default) =>
            Task.FromResult(_supply);

        // (FakeHoldersQuery only — fake smart wallet repo defined below)
        public Task<IReadOnlyDictionary<string, string>?> GetTokenAccountOwnersAsync(IReadOnlyList<string> tokenAccountAddresses, CancellationToken ct = default)
        {
            // Pro testy: vratime OwnerAddress z _holders pokud TokenHolder uz mel owner naplneny.
            var map = new Dictionary<string, string>();
            if (_holders != null)
            {
                foreach (var h in _holders)
                {
                    if (!string.IsNullOrEmpty(h.OwnerAddress) && tokenAccountAddresses.Contains(h.TokenAccountAddress))
                    {
                        map[h.TokenAccountAddress] = h.OwnerAddress;
                    }
                }
            }
            return Task.FromResult<IReadOnlyDictionary<string, string>?>(map);
        }
    }

    private sealed class FakeSmartWalletRepository : ISmartWalletRepository
    {
        public Task<IReadOnlyDictionary<string, OptimalyTrading.Domain.Entities.SmartWalletEntity>> GetActiveMapAsync(CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyDictionary<string, OptimalyTrading.Domain.Entities.SmartWalletEntity>>(
                new Dictionary<string, OptimalyTrading.Domain.Entities.SmartWalletEntity>());

        public Task<int> CountAsync(CancellationToken ct = default) => Task.FromResult(0);
        public Task AddAsync(OptimalyTrading.Domain.Entities.SmartWalletEntity entity, CancellationToken ct = default) => Task.CompletedTask;
        public Task UpdateLastSeenAsync(string address, DateTime seenAtUtc, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class FakeFunderRepository : IWalletFunderRepository
    {
        public Task<int> CountAsync(CancellationToken ct = default) => Task.FromResult(0);
        public Task<IReadOnlyList<string>> GetUntrackedWalletsAsync(IReadOnlyList<string> candidates, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<string>>(Array.Empty<string>());
        public Task UpsertAsync(OptimalyTrading.Domain.Entities.WalletFunderEdgeEntity edge, CancellationToken ct = default) => Task.CompletedTask;
        public Task<IReadOnlyDictionary<string, int>> DetectRugRingFundersAsync(int minRingSize, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyDictionary<string, int>>(new Dictionary<string, int>());
        public Task<OptimalyTrading.Domain.Entities.WalletFunderEdgeEntity?> GetFunderForAsync(string wallet, CancellationToken ct = default) =>
            Task.FromResult<OptimalyTrading.Domain.Entities.WalletFunderEdgeEntity?>(null);
        public Task<IReadOnlyDictionary<string, string>> GetFundersForAsync(IReadOnlyList<string> wallets, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyDictionary<string, string>>(new Dictionary<string, string>());
    }
}
