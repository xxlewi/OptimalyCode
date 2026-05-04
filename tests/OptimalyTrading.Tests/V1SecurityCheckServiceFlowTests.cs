using Microsoft.Extensions.Logging.Abstractions;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

/// <summary>
/// Integration tests pro V1SecurityCheckService.CheckAsync end-to-end.
/// Mock přes ISolanaTokenQuery (Sprint 2.6 adapter).
/// </summary>
public class V1SecurityCheckServiceFlowTests
{
    private const string TokenProgramId = "TokenkegQfeZyiNwAJbNbGKPFXCWuBvf9Ss623VQ5DA";
    private const string Token2022ProgramId = "TokenzQdBNbLqP5VEhdkAS6EPFLC1PHnBqCXEpPxuEb";

    private const string Mint = "TestMint000000000000000000000000000000000000";
    private const string BondingCurve = "TestBC0000000000000000000000000000000000000";

    [Fact]
    public async Task CleanLegacyMint_PassesV1()
    {
        var query = new FakeTokenQuery(
            mintData: BuildMint(hasMintAuth: false, hasFreezeAuth: false),
            mintOwner: TokenProgramId,
            bcData: BuildBondingCurve(complete: false, virtualSol: 30_000_000_000UL));
        var service = new V1SecurityCheckService(query, NullLogger<V1SecurityCheckService>.Instance);

        var result = await service.CheckAsync(Mint, BondingCurve);

        Assert.True(result.PassedV1);
        Assert.True(result.MintAuthorityDisabled);
        Assert.True(result.FreezeAuthorityDisabled);
        Assert.True(result.BondingCurveOk);
        Assert.False(result.IsToken2022);
    }

    [Fact]
    public async Task ActiveMintAuthority_FailsV1()
    {
        var query = new FakeTokenQuery(
            mintData: BuildMint(hasMintAuth: true, hasFreezeAuth: false),
            mintOwner: TokenProgramId,
            bcData: BuildBondingCurve(complete: false, virtualSol: 30_000_000_000UL));
        var service = new V1SecurityCheckService(query, NullLogger<V1SecurityCheckService>.Instance);

        var result = await service.CheckAsync(Mint, BondingCurve);

        Assert.False(result.PassedV1);
        Assert.True(result.FailReasons.HasFlag(V1FailReason.MintAuthorityActive));
    }

    [Fact]
    public async Task Token2022_NoExtensions_PassesV1WithInfoFlag()
    {
        var query = new FakeTokenQuery(
            mintData: BuildToken2022Mint(hasMintAuth: false, hasFreezeAuth: false),
            mintOwner: Token2022ProgramId,
            bcData: BuildBondingCurve(complete: false, virtualSol: 30_000_000_000UL));
        var service = new V1SecurityCheckService(query, NullLogger<V1SecurityCheckService>.Instance);

        var result = await service.CheckAsync(Mint, BondingCurve);

        Assert.True(result.IsToken2022);
        Assert.True(result.FailReasons.HasFlag(V1FailReason.Token2022Detected));
        Assert.True(result.PassedV1, "Token-2022 sám o sobě je info-only flag, neblokuje PASS");
    }

    [Fact]
    public async Task Token2022_TransferHook_FailsV1()
    {
        var query = new FakeTokenQuery(
            mintData: BuildToken2022Mint(hasMintAuth: false, hasFreezeAuth: false, withTransferHook: true),
            mintOwner: Token2022ProgramId,
            bcData: BuildBondingCurve(complete: false, virtualSol: 30_000_000_000UL));
        var service = new V1SecurityCheckService(query, NullLogger<V1SecurityCheckService>.Instance);

        var result = await service.CheckAsync(Mint, BondingCurve);

        Assert.False(result.PassedV1);
        Assert.True(result.FailReasons.HasFlag(V1FailReason.TransferHookActive));
    }

    [Fact]
    public async Task BondingCurveComplete_FailsV1()
    {
        var query = new FakeTokenQuery(
            mintData: BuildMint(hasMintAuth: false, hasFreezeAuth: false),
            mintOwner: TokenProgramId,
            bcData: BuildBondingCurve(complete: true, virtualSol: 0UL)); // migrated to Raydium
        var service = new V1SecurityCheckService(query, NullLogger<V1SecurityCheckService>.Instance);

        var result = await service.CheckAsync(Mint, BondingCurve);

        Assert.False(result.PassedV1);
        Assert.True(result.FailReasons.HasFlag(V1FailReason.BondingCurveComplete));
    }

    [Fact]
    public async Task RpcUnavailable_FailsV1WithRpcReasons()
    {
        var query = new FakeTokenQuery(mintData: null, mintOwner: null, bcData: null);
        var service = new V1SecurityCheckService(query, NullLogger<V1SecurityCheckService>.Instance);

        var result = await service.CheckAsync(Mint, BondingCurve);

        Assert.False(result.PassedV1);
        Assert.True(result.FailReasons.HasFlag(V1FailReason.MintRpcUnavailable));
        Assert.True(result.FailReasons.HasFlag(V1FailReason.BondingCurveRpcUnavailable));
    }

    // ===== Helpers =====

    private static byte[] BuildMint(bool hasMintAuth, bool hasFreezeAuth)
    {
        // Layout: 0..82 = base mint
        var data = new byte[82];
        BitConverter.GetBytes((uint)(hasMintAuth ? 1 : 0)).CopyTo(data, 0);
        BitConverter.GetBytes((uint)(hasFreezeAuth ? 1 : 0)).CopyTo(data, 46);
        return data;
    }

    private static byte[] BuildToken2022Mint(bool hasMintAuth, bool hasFreezeAuth, bool withTransferHook = false)
    {
        // Token-2022: 0..82 = mint, 82..165 = padding, 165 = account_type, 166+ = TLV.
        var size = 166 + (withTransferHook ? 4 + 64 : 0);
        var data = new byte[size];
        BitConverter.GetBytes((uint)(hasMintAuth ? 1 : 0)).CopyTo(data, 0);
        BitConverter.GetBytes((uint)(hasFreezeAuth ? 1 : 0)).CopyTo(data, 46);
        data[165] = 1; // = Mint account type
        if (withTransferHook)
        {
            BitConverter.GetBytes((ushort)14).CopyTo(data, 166); // type = TransferHook
            BitConverter.GetBytes((ushort)64).CopyTo(data, 168); // length
        }
        return data;
    }

    private static byte[] BuildBondingCurve(bool complete, ulong virtualSol)
    {
        // 49 bytes Pump.fun layout
        var data = new byte[49];
        // 0-7: discriminator (whatever)
        // 16-23: virtualSolReserves (u64)
        BitConverter.GetBytes(virtualSol).CopyTo(data, 16);
        data[48] = (byte)(complete ? 1 : 0);
        return data;
    }

    private sealed class FakeTokenQuery : ISolanaTokenQuery
    {
        private readonly byte[]? _mintData;
        private readonly string? _mintOwner;
        private readonly byte[]? _bcData;

        public FakeTokenQuery(byte[]? mintData, string? mintOwner, byte[]? bcData)
        {
            _mintData = mintData;
            _mintOwner = mintOwner;
            _bcData = bcData;
        }

        public Task<SolanaAccountInfo?> GetAccountInfoAsync(string address, CancellationToken ct = default)
        {
            // První volání = mint, druhé = bonding curve. Rozlišíme adresou.
            if (address.StartsWith("TestMint", StringComparison.Ordinal))
            {
                if (_mintData == null) return Task.FromResult<SolanaAccountInfo?>(null);
                return Task.FromResult<SolanaAccountInfo?>(
                    new SolanaAccountInfo(Convert.ToBase64String(_mintData), _mintOwner ?? ""));
            }
            else
            {
                if (_bcData == null) return Task.FromResult<SolanaAccountInfo?>(null);
                return Task.FromResult<SolanaAccountInfo?>(
                    new SolanaAccountInfo(Convert.ToBase64String(_bcData), ""));
            }
        }
    }
}
