using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

/// <summary>
/// Unit tests pro V1 SPL Token Mint a Pump.fun Bonding Curve byte parsery.
/// Layout reference:
///   Mint legacy:    https://github.com/solana-labs/solana-program-library/.../token/program/src/state.rs (82 bytes)
///   Bonding curve:  https://github.com/pump-fun/pump-fun-program (49 bytes)
/// </summary>
public class V1MintAndBondingCurveParserTests
{
    // ===== TryParseMint =====

    [Fact]
    public void Mint_BothAuthoritiesActive()
    {
        var data = BuildMint(hasMintAuth: true, hasFreezeAuth: true);
        var ok = V1SecurityCheckService.TryParseMint(data, out var hasMint, out var hasFreeze);
        Assert.True(ok);
        Assert.True(hasMint);
        Assert.True(hasFreeze);
    }

    [Fact]
    public void Mint_BothAuthoritiesDisabled()
    {
        var data = BuildMint(hasMintAuth: false, hasFreezeAuth: false);
        var ok = V1SecurityCheckService.TryParseMint(data, out var hasMint, out var hasFreeze);
        Assert.True(ok);
        Assert.False(hasMint);
        Assert.False(hasFreeze);
    }

    [Fact]
    public void Mint_MintActive_FreezeDisabled()
    {
        var data = BuildMint(hasMintAuth: true, hasFreezeAuth: false);
        V1SecurityCheckService.TryParseMint(data, out var hasMint, out var hasFreeze);
        Assert.True(hasMint);
        Assert.False(hasFreeze);
    }

    [Fact]
    public void Mint_DataTooShort_ReturnsFalse()
    {
        var data = new byte[40]; // < 50 bytes minimum
        var ok = V1SecurityCheckService.TryParseMint(data, out var hasMint, out var hasFreeze);
        Assert.False(ok);
        Assert.False(hasMint);
        Assert.False(hasFreeze);
    }

    [Fact]
    public void Mint_EmptyData_ReturnsFalse()
    {
        var ok = V1SecurityCheckService.TryParseMint(Array.Empty<byte>(), out _, out _);
        Assert.False(ok);
    }

    [Fact]
    public void Mint_LayoutCompatibleForToken2022()
    {
        // Token-2022 zachovava prvnich 82 bytes layout = parser MUSI fungovat na obou.
        var data = BuildMint(hasMintAuth: false, hasFreezeAuth: true);
        var resized = new byte[256]; // Token-2022 ma vetsi data (extensions)
        Array.Copy(data, resized, 82);
        resized[165] = 1; // account_type byte (Token-2022 specific)

        var ok = V1SecurityCheckService.TryParseMint(resized, out var hasMint, out var hasFreeze);
        Assert.True(ok);
        Assert.False(hasMint);
        Assert.True(hasFreeze);
    }

    // ===== TryParseBondingCurve =====

    [Fact]
    public void BondingCurve_FreshlyCreated_NotComplete()
    {
        var data = BuildBondingCurve(complete: false, virtualSol: 30_000_000_000UL); // 30 SOL
        var ok = V1SecurityCheckService.TryParseBondingCurve(data, out var complete, out var vSol);
        Assert.True(ok);
        Assert.False(complete);
        Assert.Equal(30_000_000_000UL, vSol);
    }

    [Fact]
    public void BondingCurve_Migrated_Complete()
    {
        var data = BuildBondingCurve(complete: true, virtualSol: 0UL);
        var ok = V1SecurityCheckService.TryParseBondingCurve(data, out var complete, out _);
        Assert.True(ok);
        Assert.True(complete);
    }

    [Fact]
    public void BondingCurve_LargeReserves()
    {
        var data = BuildBondingCurve(complete: false, virtualSol: 1_000_000_000_000UL); // 1000 SOL
        V1SecurityCheckService.TryParseBondingCurve(data, out _, out var vSol);
        Assert.Equal(1_000_000_000_000UL, vSol);
    }

    [Fact]
    public void BondingCurve_DataTooShort_ReturnsFalse()
    {
        var data = new byte[40]; // < 49 bytes minimum
        var ok = V1SecurityCheckService.TryParseBondingCurve(data, out var complete, out var vSol);
        Assert.False(ok);
        Assert.False(complete);
        Assert.Equal(0UL, vSol);
    }

    [Fact]
    public void BondingCurve_ZeroReserves_DetectedAsAnomaly()
    {
        // 49B layout valid, ale virtualSol=0 = anomalie (curve nezustane bez SOL)
        var data = BuildBondingCurve(complete: false, virtualSol: 0UL);
        var ok = V1SecurityCheckService.TryParseBondingCurve(data, out _, out var vSol);
        Assert.True(ok);
        Assert.Equal(0UL, vSol);
        // Caller (V1SecurityCheckService) bude flagovat jako BondingCurveInvalid pri vSol==0.
    }

    // ===== Helpers =====

    private static byte[] BuildMint(bool hasMintAuth, bool hasFreezeAuth)
    {
        // SPL Token Mint layout (82 bytes):
        //  0-3:   mint_authority_option (u32)
        //  4-35:  mint_authority pubkey
        //  36-43: supply (u64)
        //  44:    decimals (u8)
        //  45:    is_initialized (u8)
        //  46-49: freeze_authority_option (u32)
        //  50-81: freeze_authority pubkey
        var data = new byte[82];
        BitConverter.GetBytes((uint)(hasMintAuth ? 1 : 0)).CopyTo(data, 0);
        BitConverter.GetBytes((uint)(hasFreezeAuth ? 1 : 0)).CopyTo(data, 46);
        return data;
    }

    private static byte[] BuildBondingCurve(bool complete, ulong virtualSol)
    {
        // 49 bytes Pump.fun bonding curve layout
        var data = new byte[49];
        // 0-7:   discriminator (irelevantni pro nas)
        // 8-15:  virtualTokenReserves
        // 16-23: virtualSolReserves (u64)
        BitConverter.GetBytes(virtualSol).CopyTo(data, 16);
        // 24-39: real reserves (irelevantni)
        // 40-47: tokenTotalSupply (irelevantni)
        // 48:    complete (bool)
        data[48] = (byte)(complete ? 1 : 0);
        return data;
    }
}
