using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

public class V3HoldersScoreTests
{
    private static int Score(decimal top10, decimal dev, decimal bc, decimal whale, out V3FailReason fail)
    {
        fail = V3FailReason.None;
        return V3HoldersService.CalculateScore(top10, dev, bc, whale, ref fail);
    }

    [Fact]
    public void HealthyDistribution_FullScore()
    {
        // Top 10 < 20% (+1), dev < 1% (+1), bc < 5% (+1), no whale = 13 → clamp 10
        var score = Score(top10: 15m, dev: 0.5m, bc: 3m, whale: 5m, out var fail);
        Assert.Equal(10, score);
        Assert.Equal(V3FailReason.None, fail);
    }

    [Fact]
    public void ExtremeWhaleConcentration_HardPenalty()
    {
        // Top 10 = 80% (-3), dev 30% (-3), bc 5% (= MigratingPct hraniční, no bonus), whale 35% (-2)
        // 10 - 3 - 3 - 2 = 2
        var score = Score(top10: 80m, dev: 30m, bc: 5m, whale: 35m, out var fail);
        Assert.Equal(2, score);
        Assert.True(fail.HasFlag(V3FailReason.Top10ConcentrationExtreme));
        Assert.True(fail.HasFlag(V3FailReason.DevHoldingHigh));
        Assert.True(fail.HasFlag(V3FailReason.SingleWhaleDetected));
    }

    [Fact]
    public void Top10MediumConcentration_OneOff()
    {
        // top10 = 35% → -1 (medium), žádné jiné penalty = 9
        var score = Score(top10: 35m, dev: 0m, bc: 50m, whale: 0m, out var fail);
        Assert.Equal(9, score);
        Assert.True(fail.HasFlag(V3FailReason.Top10ConcentrationMedium));
    }

    [Fact]
    public void DevMediumHolding_MinusOne()
    {
        var score = Score(top10: 25m, dev: 15m, bc: 50m, whale: 0m, out var fail);
        Assert.Equal(9, score);
        Assert.True(fail.HasFlag(V3FailReason.DevHoldingMedium));
    }

    [Fact]
    public void BondingCurveStuck_MinusTwo()
    {
        // bc 90% → -2 (žádný organic interest), top10=5% = good distribution +1
        // 10 - 2 + 1 = 9
        var score = Score(top10: 5m, dev: 0m, bc: 90m, whale: 0m, out var fail);
        Assert.Equal(9, score);
        Assert.True(fail.HasFlag(V3FailReason.BondingCurveStuck));
    }

    [Fact]
    public void BondingCurveStuck_NoOrganicHolders_MinusTwoFlat()
    {
        // bc 95%, top 10 = 0 (zadna organic holders) → no bonus, jen -2 BC stuck = 8
        var score = Score(top10: 0m, dev: 0m, bc: 95m, whale: 0m, out var fail);
        Assert.Equal(8, score);
        Assert.True(fail.HasFlag(V3FailReason.BondingCurveStuck));
    }

    [Fact]
    public void BondingCurveMigrating_PlusOne()
    {
        // bc 3% → +1 (token before migration)
        var score = Score(top10: 25m, dev: 0m, bc: 3m, whale: 0m, out var fail);
        Assert.Equal(10, score); // base 10, no penalty (top10=25 nepenalizuje), +1 BC migrating → clamp 10
    }

    [Fact]
    public void SingleWhale_MinusTwo()
    {
        // whale 35% (mimo dev/bc) → -2
        var score = Score(top10: 25m, dev: 0m, bc: 50m, whale: 35m, out var fail);
        Assert.Equal(8, score);
        Assert.True(fail.HasFlag(V3FailReason.SingleWhaleDetected));
    }

    [Fact]
    public void RpcUnavailable_NoTop10Penalty()
    {
        // Pri HoldersRpcUnavailable nepenalizujeme — totalSupply nebudeme znat
        var fail = V3FailReason.HoldersRpcUnavailable;
        var score = V3HoldersService.CalculateScore(top10Pct: 80m, devPct: 30m, bcPct: 5m, topNonDevBcPct: 35m, ref fail);
        Assert.Equal(10, score); // žádné penalty kdyz RPC failed
        Assert.False(fail.HasFlag(V3FailReason.Top10ConcentrationExtreme));
    }

    [Fact]
    public void ScoreClampedZero()
    {
        var score = Score(top10: 90m, dev: 50m, bc: 95m, whale: 50m, out _);
        Assert.Equal(0, score);
    }

    [Fact]
    public void ScoreClampedTen()
    {
        var score = Score(top10: 10m, dev: 0.1m, bc: 2m, whale: 0m, out _);
        Assert.Equal(10, score);
    }
}
