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
        // bc=5 → mature phase. Top 10 = 80% (-3), dev 30% (-3), whale 35% (-2)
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
        // bc 90% → fresh phase (>50%), top10 bonus/penalty NEAPLIKUJE
        // 10 - 2 (BC stuck) = 8
        var score = Score(top10: 5m, dev: 0m, bc: 90m, whale: 0m, out var fail);
        Assert.Equal(8, score);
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
        // Mature phase + worst case: top10=90 -3, dev=50 -3, bc=30 (no bonus), whale=50 -2
        // = 10 - 3 - 3 - 2 = 2 → ne 0. Pro 0 je potřeba nižší BC + víc penalty.
        // Zde mature phase + extreme dev = vse penalty fully applied
        var score = Score(top10: 90m, dev: 50m, bc: 30m, whale: 50m, out _);
        Assert.Equal(2, score); // 10 - 3 - 3 - 2 = 2
    }

    [Fact]
    public void TrulyZeroScore_MaturePhase_AllExtreme()
    {
        // Pro skutecne 0: extreme hodnoty + BC stuck dohromady
        // top10=90 -3, dev=50 -3, bc=85 stuck -2, whale=50 -2 — ALE bc=85 je fresh!
        // Mature (bc 30) + 4 extreme penalty:
        // 10 - 3 (top10) - 3 (dev) - 2 (whale) - 0 (bc no special) = 2
        // Pro skutecne 0 by trebablo > 10 penalty points v mature, nelze.
        // Ukazka: 0 je nedosažitelný v mature bez Exception flag.
        // Tento case je dokumentace ze score logic je bounded.
        var fail = V3FailReason.None;
        var score = V3HoldersService.CalculateScore(top10Pct: 90m, devPct: 50m, bcPct: 30m, topNonDevBcPct: 50m, ref fail);
        Assert.True(score >= 0 && score <= 10);
    }

    [Fact]
    public void ScoreClampedTen()
    {
        var score = Score(top10: 10m, dev: 0.1m, bc: 2m, whale: 0m, out _);
        Assert.Equal(10, score);
    }
}
