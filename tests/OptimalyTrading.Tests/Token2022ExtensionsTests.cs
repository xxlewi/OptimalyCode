using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

public class Token2022ExtensionsTests
{
    private const int AccountTypeIndex = 165;
    private const int TlvStart = 166;

    /// <summary>Vytvori syntheticky Token-2022 Mint buffer s zadanymi extension typy.</summary>
    private static byte[] BuildMint(params (ushort Type, byte[] Value)[] extensions)
    {
        var totalSize = TlvStart;
        foreach (var (_, value) in extensions)
        {
            totalSize += 4 + value.Length;
        }

        var data = new byte[totalSize];
        // base mint data (0..82) zustava nula — pro test irelevantni
        data[AccountTypeIndex] = 1; // = Mint

        var i = TlvStart;
        foreach (var (type, value) in extensions)
        {
            BitConverter.GetBytes(type).CopyTo(data, i);
            BitConverter.GetBytes((ushort)value.Length).CopyTo(data, i + 2);
            value.CopyTo(data, i + 4);
            i += 4 + value.Length;
        }
        return data;
    }

    [Fact]
    public void NoExtensions_ReturnsAllFalse()
    {
        var data = BuildMint();
        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);

        Assert.False(ext.HasTransferHook);
        Assert.False(ext.HasPermanentDelegate);
        Assert.False(ext.HasTransferFeeConfig);
        Assert.False(ext.HasMintCloseAuthority);
        Assert.False(ext.HasNonTransferable);
        Assert.False(ext.HasDefaultAccountStateFrozen);
        Assert.False(ext.HasConfidentialTransferMint);
    }

    [Fact]
    public void TransferHook_Detected()
    {
        // Type 14 = TransferHook, value muze byt cokoliv (32B authority + 32B program)
        var data = BuildMint((14, new byte[64]));
        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);
        Assert.True(ext.HasTransferHook);
    }

    [Fact]
    public void PermanentDelegate_Detected()
    {
        // Type 12 = PermanentDelegate (32B pubkey)
        var data = BuildMint((12, new byte[32]));
        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);
        Assert.True(ext.HasPermanentDelegate);
    }

    [Fact]
    public void TransferFeeConfig_Detected()
    {
        // Type 1 = TransferFeeConfig
        var data = BuildMint((1, new byte[108]));
        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);
        Assert.True(ext.HasTransferFeeConfig);
    }

    [Fact]
    public void MintCloseAuthority_Detected()
    {
        // Type 3 = MintCloseAuthority (32B pubkey option)
        var data = BuildMint((3, new byte[32]));
        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);
        Assert.True(ext.HasMintCloseAuthority);
    }

    [Fact]
    public void NonTransferable_Detected()
    {
        // Type 9 = NonTransferable (zero data)
        var data = BuildMint((9, Array.Empty<byte>()));
        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);
        Assert.True(ext.HasNonTransferable);
    }

    [Fact]
    public void DefaultAccountStateFrozen_DetectsOnlyFrozen()
    {
        // Type 6 = DefaultAccountState (1 byte enum: 0=Uninit, 1=Initialized, 2=Frozen)
        var initialized = BuildMint((6, new byte[] { 1 }));
        var frozen = BuildMint((6, new byte[] { 2 }));

        Assert.False(V1SecurityCheckService.ScanToken2022Extensions(initialized).HasDefaultAccountStateFrozen);
        Assert.True(V1SecurityCheckService.ScanToken2022Extensions(frozen).HasDefaultAccountStateFrozen);
    }

    [Fact]
    public void MultipleExtensions_AllDetected()
    {
        var data = BuildMint(
            (14, new byte[64]),  // TransferHook
            (1, new byte[108]),  // TransferFeeConfig
            (12, new byte[32])   // PermanentDelegate
        );
        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);
        Assert.True(ext.HasTransferHook);
        Assert.True(ext.HasTransferFeeConfig);
        Assert.True(ext.HasPermanentDelegate);
    }

    [Fact]
    public void NonMintAccountType_SkipsScan()
    {
        var data = BuildMint((14, new byte[64]));
        data[AccountTypeIndex] = 2; // = Account (ne Mint)

        var ext = V1SecurityCheckService.ScanToken2022Extensions(data);
        Assert.False(ext.HasTransferHook); // sanity skip pro nemint
    }

    [Fact]
    public void DataTooShort_ReturnsAllFalse()
    {
        var ext = V1SecurityCheckService.ScanToken2022Extensions(new byte[100]);
        Assert.False(ext.HasTransferHook);
    }

    [Fact]
    public void UninitializedTypeZero_StopsScan()
    {
        // Buffer kde po validne extension nasleduji nuly (type=0, length=0)
        var data = BuildMint((14, new byte[8]));
        var bigger = new byte[data.Length + 100]; // dalsi nuly
        Array.Copy(data, bigger, data.Length);

        var ext = V1SecurityCheckService.ScanToken2022Extensions(bigger);
        Assert.True(ext.HasTransferHook); // validni extension je videt
    }
}
