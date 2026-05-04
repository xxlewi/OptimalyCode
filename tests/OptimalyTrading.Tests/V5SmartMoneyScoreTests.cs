using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

public class V5SmartMoneyScoreTests
{
    private static int Score(int kol, int whale, int sm, int sniper, int dev, out V5Signal signal)
    {
        signal = V5Signal.None;
        return V5SmartMoneyService.CalculateScore(kol, whale, sm, sniper, dev, ref signal);
    }

    [Fact]
    public void NoSmartHits_NoDevs_ScoreZero_NoActivity()
    {
        var score = Score(0, 0, 0, 0, 0, out var signal);
        Assert.Equal(0, score);
        Assert.True(signal.HasFlag(V5Signal.NoSmartActivity));
    }

    [Fact]
    public void OneKolBuy_PlusTwo()
    {
        var score = Score(kol: 1, whale: 0, sm: 0, sniper: 0, dev: 0, out var signal);
        Assert.Equal(2, score);
        Assert.True(signal.HasFlag(V5Signal.KolBuying));
    }

    [Fact]
    public void OneWhaleBuy_PlusThree()
    {
        var score = Score(0, whale: 1, sm: 0, 0, 0, out var signal);
        Assert.Equal(3, score);
        Assert.True(signal.HasFlag(V5Signal.WhaleBuying));
    }

    [Fact]
    public void OneSmartMoneyBuy_PlusThree()
    {
        var score = Score(0, 0, sm: 1, 0, 0, out var signal);
        Assert.Equal(3, score);
        Assert.True(signal.HasFlag(V5Signal.SmartMoneyBuying));
    }

    [Fact]
    public void OneSniperBuy_PlusOne()
    {
        var score = Score(0, 0, 0, sniper: 1, 0, out var signal);
        Assert.Equal(1, score);
        Assert.True(signal.HasFlag(V5Signal.SniperBuying));
    }

    [Fact]
    public void TwoBuys_ClusterBonus_PlusTwo()
    {
        // 1 KOL (+2) + 1 Sniper (+1) + cluster (+2) = 5
        var score = Score(kol: 1, whale: 0, sm: 0, sniper: 1, 0, out var signal);
        Assert.Equal(5, score);
        Assert.True(signal.HasFlag(V5Signal.Cluster));
        Assert.False(signal.HasFlag(V5Signal.StrongCluster));
    }

    [Fact]
    public void ThreePlusBuys_StrongCluster_PlusThree()
    {
        // 1 KOL (+2) + 1 Whale (+3) + 1 SmartMoney (+3) + StrongCluster (+3) = 11 → clamp 10
        var score = Score(kol: 1, whale: 1, sm: 1, sniper: 0, 0, out var signal);
        Assert.Equal(10, score);
        Assert.True(signal.HasFlag(V5Signal.StrongCluster));
        Assert.False(signal.HasFlag(V5Signal.Cluster)); // Strong nahrazuje
    }

    [Fact]
    public void DeveloperFlag_NegativeScore_ClampZero()
    {
        // 1 dev (-3) — žádné jiné = -3 → clamp 0
        var score = Score(0, 0, 0, 0, dev: 1, out var signal);
        Assert.Equal(0, score);
        Assert.True(signal.HasFlag(V5Signal.KnownDeveloper));
    }

    [Fact]
    public void DeveloperOffsetsSmartMoney()
    {
        // 1 SmartMoney (+3) + 1 Dev (-3) = 0
        var score = Score(0, 0, sm: 1, 0, dev: 1, out var signal);
        Assert.Equal(0, score);
        Assert.True(signal.HasFlag(V5Signal.SmartMoneyBuying));
        Assert.True(signal.HasFlag(V5Signal.KnownDeveloper));
    }

    [Fact]
    public void MultipleKols_AccumulatesByCount()
    {
        // 3 KOLs (+2 each = 6) + StrongCluster (+3) = 9
        var score = Score(kol: 3, whale: 0, sm: 0, sniper: 0, 0, out var signal);
        Assert.Equal(9, score);
        Assert.True(signal.HasFlag(V5Signal.KolBuying));
        Assert.True(signal.HasFlag(V5Signal.StrongCluster));
    }

    [Fact]
    public void MaxScore_ClampedTen()
    {
        // 5 SmartMoney (+15) + StrongCluster (+3) = 18 → clamp 10
        var score = Score(0, 0, sm: 5, 0, 0, out var signal);
        Assert.Equal(10, score);
    }

    [Fact]
    public void MixedSmartAndDev_ProperOffset()
    {
        // 2 SmartMoney (+6) + Cluster (+2) + 1 dev (-3) = 5
        var score = Score(0, 0, sm: 2, 0, dev: 1, out var signal);
        Assert.Equal(5, score);
        Assert.True(signal.HasFlag(V5Signal.SmartMoneyBuying));
        Assert.True(signal.HasFlag(V5Signal.Cluster));
        Assert.True(signal.HasFlag(V5Signal.KnownDeveloper));
    }
}
