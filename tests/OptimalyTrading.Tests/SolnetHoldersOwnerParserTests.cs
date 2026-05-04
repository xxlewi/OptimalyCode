using OptimalyTrading.Infrastructure.Solana;
using Solnet.Rpc.Models;
using Solnet.Wallet.Utilities;

namespace OptimalyTrading.Tests;

/// <summary>
/// Sprint 3.6: Unit tests pro SolnetHoldersQuery.MapOwners — extraktor owner
/// pubkey z SPL Token Account binary layout (bytes 32-63).
/// Critical pro phase 3 owner identification (dev wallet + bonding curve match).
/// </summary>
public class SolnetHoldersOwnerParserTests
{
    [Fact]
    public void ValidTokenAccount_ParsesOwnerCorrectly()
    {
        var ownerKnown = "BGouibyGF98D2GexBBGvuh9DyrmPgcahU3eVnvmFgLSo"; // real Pump.fun BC PDA
        var data = BuildTokenAccount(mintBase58: "Mint000000000000000000000000000000000000000", ownerBase58: ownerKnown, amount: 1_000_000_000UL);
        var addresses = new[] { "tokenAccount1" };
        var accounts = new[] { MakeAccountInfo(data) };

        var owners = SolnetHoldersQuery.MapOwners(addresses, accounts);

        Assert.Single(owners);
        Assert.Equal(ownerKnown, owners["tokenAccount1"]);
    }

    [Fact]
    public void DataTooShort_SkipsAccount()
    {
        // < 64 bytes = nedostatecny pro owner extraction
        var addresses = new[] { "tokenAccount1" };
        var accounts = new[] { MakeAccountInfo(new byte[32]) }; // jen mint, ne owner

        var owners = SolnetHoldersQuery.MapOwners(addresses, accounts);

        Assert.Empty(owners);
    }

    [Fact]
    public void NullAccount_Skipped()
    {
        var addresses = new[] { "tokenAccount1", "tokenAccount2" };
        var accounts = new AccountInfo?[] {
            null,
            MakeAccountInfo(BuildTokenAccount("Mint", "Owner111111111111111111111111111111111111111", 100UL))
        };

        var owners = SolnetHoldersQuery.MapOwners(addresses, accounts);

        // Jen druhy se parsuje
        Assert.Single(owners);
        Assert.True(owners.ContainsKey("tokenAccount2"));
        Assert.False(owners.ContainsKey("tokenAccount1"));
    }

    [Fact]
    public void MultipleAccounts_AllParsed()
    {
        var owner1 = "BGouibyGF98D2GexBBGvuh9DyrmPgcahU3eVnvmFgLSo";
        var owner2 = "FMf9xv6So1nNCjcNCDqrNJSdhrRKMmo9fhZ1gzAoajim";
        var owner3 = "5FqUo9aBjsp7QeeyN6Vi2ZmF2fjS4H5EU7wnAQwPy17z";
        var addresses = new[] { "ta1", "ta2", "ta3" };
        var accounts = new[] {
            MakeAccountInfo(BuildTokenAccount("M", owner1, 100UL)),
            MakeAccountInfo(BuildTokenAccount("M", owner2, 200UL)),
            MakeAccountInfo(BuildTokenAccount("M", owner3, 300UL))
        };

        var owners = SolnetHoldersQuery.MapOwners(addresses, accounts);

        Assert.Equal(3, owners.Count);
        Assert.Equal(owner1, owners["ta1"]);
        Assert.Equal(owner2, owners["ta2"]);
        Assert.Equal(owner3, owners["ta3"]);
    }

    [Fact]
    public void EmptyDataList_Skipped()
    {
        var addresses = new[] { "tokenAccount1" };
        var accounts = new[] { new AccountInfo { Data = new List<string>() } };

        var owners = SolnetHoldersQuery.MapOwners(addresses, accounts);

        Assert.Empty(owners);
    }

    [Fact]
    public void Token2022Account_ParsesAsLegacy()
    {
        // Token-2022 token accounts maji prvnich 165 bytes IDENTICKY se SPL Token.
        // Bytes 32-63 = owner pubkey (stejne). Layout extension je az po byte 165.
        // Parser MUSI fungovat na obou.
        var owner = "DRiP2Pn2K6fuMLKQmt5rZWyHiUZ6WK3GChEySUpHSS4x";
        var data = BuildTokenAccount("Mint", owner, 50UL);
        // Add Token-2022 extensions (po byte 165)
        var extended = new byte[200];
        Array.Copy(data, extended, 165);
        // Bytes 165-200 padding/extensions (irelevantni pro owner extraction)

        var addresses = new[] { "ta1" };
        var accounts = new[] { MakeAccountInfo(extended) };

        var owners = SolnetHoldersQuery.MapOwners(addresses, accounts);

        Assert.Single(owners);
        Assert.Equal(owner, owners["ta1"]);
    }

    // ===== Helpers =====

    private static byte[] BuildTokenAccount(string mintBase58, string ownerBase58, ulong amount)
    {
        var data = new byte[165];
        // bytes 0-31: mint pubkey
        var mintBytes = DecodeBase58OrDefault(mintBase58);
        Array.Copy(mintBytes, 0, data, 0, 32);
        // bytes 32-63: owner pubkey
        var ownerBytes = DecodeBase58OrDefault(ownerBase58);
        Array.Copy(ownerBytes, 0, data, 32, 32);
        // bytes 64-71: amount u64
        BitConverter.GetBytes(amount).CopyTo(data, 64);
        // zbytek: state, delegate, atd. — pro nas parser nezajimavy
        return data;
    }

    private static byte[] DecodeBase58OrDefault(string base58)
    {
        try
        {
            var decoded = Encoders.Base58.DecodeData(base58);
            if (decoded.Length == 32) return decoded;
            // padding pokud short
            var padded = new byte[32];
            Array.Copy(decoded, padded, Math.Min(decoded.Length, 32));
            return padded;
        }
        catch
        {
            return new byte[32]; // zero pubkey fallback pro test stringy co nejsou validni base58
        }
    }

    private static AccountInfo MakeAccountInfo(byte[] data) => new AccountInfo
    {
        Data = new List<string> { Convert.ToBase64String(data) },
        Owner = "TokenkegQfeZyiNwAJbNbGKPFXCWuBvf9Ss623VQ5DA"
    };
}
