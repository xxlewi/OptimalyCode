using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

/// <summary>
/// Representative Pump.fun mainnet layout tests. Buduje synthetic data podle reálné Token-2022
/// spec a Pump.fun bonding curve layout. Reálný capture by vyžadoval network — tyto testy slouží
/// jako "shape contract" — pokud se Pump.fun layout změní (Pump.fun v3?), tyto testy padnou.
/// </summary>
public class RealMainnetFixtureTests
{
    [Fact]
    public void Token2022Mint_NoExtensions_ParsesAsClean()
    {
        // Pump.fun fresh token: Token-2022 program, mint+freeze authority disabled, žádné extensions.
        var data = BuildToken2022Mint(hasMintAuth: false, hasFreezeAuth: false);

        Assert.True(V1SecurityCheckService.TryParseMint(data, out var hasMint, out var hasFreeze));
        Assert.False(hasMint);
        Assert.False(hasFreeze);

        Assert.Equal(1, data[165]); // sanity: account_type = Mint

        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);
        Assert.False(ext.HasTransferHook);
        Assert.False(ext.HasPermanentDelegate);
        Assert.False(ext.HasTransferFeeConfig);
        Assert.False(ext.HasMintCloseAuthority);
        Assert.False(ext.HasNonTransferable);
        Assert.False(ext.HasConfidentialTransferMint);
        Assert.False(ext.HasDefaultAccountStateFrozen);
        Assert.NotNull(ext.UnknownTypes);
        Assert.Empty(ext.UnknownTypes);
    }

    [Fact]
    public void Token2022Mint_WithTransferHook_DetectedAsHoneypot()
    {
        var data = BuildToken2022Mint(hasMintAuth: false, hasFreezeAuth: false,
            extensions: new[] { ((ushort)14, new byte[64]) }); // type 14 = TransferHook

        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);
        Assert.True(ext.HasTransferHook);
        Assert.False(ext.HasTransferFeeConfig);
    }

    [Fact]
    public void Token2022Mint_WithMultipleExtensions_AllDetected()
    {
        var data = BuildToken2022Mint(hasMintAuth: false, hasFreezeAuth: false,
            extensions: new[]
            {
                ((ushort)1, new byte[108]),   // TransferFeeConfig
                ((ushort)3, new byte[32]),    // MintCloseAuthority
                ((ushort)9, Array.Empty<byte>()), // NonTransferable
            });

        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);
        Assert.True(ext.HasTransferFeeConfig);
        Assert.True(ext.HasMintCloseAuthority);
        Assert.True(ext.HasNonTransferable);
    }

    [Fact]
    public void Token2022Mint_WithUnknownExtension_LoggedForward()
    {
        // Type 99 = neexistující v Token-2022 spec → forward-compat detection.
        var data = BuildToken2022Mint(hasMintAuth: false, hasFreezeAuth: false,
            extensions: new[] { ((ushort)99, new byte[16]) });

        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);
        Assert.NotNull(ext.UnknownTypes);
        Assert.Single(ext.UnknownTypes);
        Assert.Equal(99, ext.UnknownTypes[0]);
    }

    [Fact]
    public void Token2022Mint_KnownSafeExtension_NotInUnknownList()
    {
        // Type 7 = ImmutableOwner (account-only, ne mint), explicitly safe.
        var data = BuildToken2022Mint(hasMintAuth: false, hasFreezeAuth: false,
            extensions: new[] { ((ushort)7, Array.Empty<byte>()) });

        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);
        Assert.NotNull(ext.UnknownTypes);
        Assert.Empty(ext.UnknownTypes); // safe types se neloggují
    }

    [Fact]
    public void PumpFunBondingCurve_FreshlyCreated_VirtualSol30()
    {
        // Fresh Pump.fun token má virtualSolReserves ~30 SOL (default seed).
        var data = BuildBondingCurve(complete: false, virtualSol: 30_000_000_000UL);

        Assert.True(V1SecurityCheckService.TryParseBondingCurve(data, out var complete, out var vSol));
        Assert.False(complete);
        Assert.Equal(30_000_000_000UL, vSol);
    }

    [Fact]
    public void PumpFunBondingCurve_AfterMigration_CompleteFlag()
    {
        var data = BuildBondingCurve(complete: true, virtualSol: 0UL);

        Assert.True(V1SecurityCheckService.TryParseBondingCurve(data, out var complete, out _));
        Assert.True(complete); // = migrated to Raydium
    }

    // ===== Builders modelující reálné layouty =====

    private static byte[] BuildToken2022Mint(bool hasMintAuth, bool hasFreezeAuth, (ushort Type, byte[] Value)[]? extensions = null)
    {
        extensions ??= Array.Empty<(ushort, byte[])>();
        var tlvSize = extensions.Sum(e => 4 + e.Value.Length);
        var totalSize = 166 + tlvSize;
        var data = new byte[totalSize];

        // 0..82 base mint (kompatibilní se SPL Token)
        BitConverter.GetBytes((uint)(hasMintAuth ? 1 : 0)).CopyTo(data, 0);
        BitConverter.GetBytes((uint)(hasFreezeAuth ? 1 : 0)).CopyTo(data, 46);

        // 82..164 padding (zeros)
        // 165 = account_type byte
        data[165] = 1; // = Mint

        // 166+ TLV extensions
        var i = 166;
        foreach (var (type, value) in extensions)
        {
            BitConverter.GetBytes(type).CopyTo(data, i);
            BitConverter.GetBytes((ushort)value.Length).CopyTo(data, i + 2);
            value.CopyTo(data, i + 4);
            i += 4 + value.Length;
        }
        return data;
    }

    private static byte[] BuildBondingCurve(bool complete, ulong virtualSol)
    {
        var data = new byte[49];
        BitConverter.GetBytes(virtualSol).CopyTo(data, 16);
        data[48] = (byte)(complete ? 1 : 0);
        return data;
    }
}
