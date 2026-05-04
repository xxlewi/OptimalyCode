using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

/// <summary>
/// Sprint 3.5: phase-aware top10/whale penalty test.
/// Fresh phase (BC > 50%) = sniper boti drzi vetsinu organic = ne risk.
/// Mature phase (BC ≤ 50%) = top10/whale concentration je real risk.
/// </summary>
public class V3PhaseAwareTests
{
    private static int Score(decimal top10, decimal dev, decimal bc, decimal whale, out V3FailReason fail)
    {
        fail = V3FailReason.None;
        return V3HoldersService.CalculateScore(top10, dev, bc, whale, ref fail);
    }

    [Fact]
    public void FreshPhase_HighTop10_NoPenalty()
    {
        // BC = 70% (> 50% threshold = fresh phase)
        // top10 organic = 80% (high concentration ALE fresh phase = sniper natural state)
        // Sprint 3.5: top10 penalty se NEAPLIKUJE.
        var score = Score(top10: 80m, dev: 0m, bc: 70m, whale: 0m, out var fail);
        Assert.False(fail.HasFlag(V3FailReason.Top10ConcentrationExtreme));
        Assert.False(fail.HasFlag(V3FailReason.Top10ConcentrationHigh));
        // 10 - 0 (top10 skip kvuli fresh) - 0 (BC 70 < 80 stuck) = 10
        Assert.Equal(10, score);
    }

    [Fact]
    public void MaturePhase_HighTop10_FullPenalty()
    {
        // BC = 30% (< 50% = mature phase)
        // top10 = 80% = real whale concentration risk
        var score = Score(top10: 80m, dev: 0m, bc: 30m, whale: 0m, out var fail);
        Assert.True(fail.HasFlag(V3FailReason.Top10ConcentrationExtreme));
        Assert.Equal(7, score); // 10 - 3 (extreme top10)
    }

    [Fact]
    public void FreshPhase_SingleWhale_NoPenalty()
    {
        // Fresh phase + sniper drzi 40% (mimo dev/BC) = natural sniping, ne dump risk
        var score = Score(top10: 50m, dev: 0m, bc: 60m, whale: 40m, out var fail);
        Assert.False(fail.HasFlag(V3FailReason.SingleWhaleDetected));
        Assert.Equal(10, score); // top10 skip + whale skip = clean
    }

    [Fact]
    public void MaturePhase_SingleWhale_AppliesPenalty()
    {
        // Mature phase + 40% single whale = real dump leverage
        var score = Score(top10: 25m, dev: 0m, bc: 30m, whale: 40m, out var fail);
        Assert.True(fail.HasFlag(V3FailReason.SingleWhaleDetected));
        Assert.Equal(8, score); // 10 - 2 (whale)
    }

    [Fact]
    public void FreshPhase_DevHolding_StillPenalized()
    {
        // Dev holding = rugpull risk, platí v BOTH phase (fresh i mature)
        var score = Score(top10: 50m, dev: 25m, bc: 60m, whale: 0m, out var fail);
        Assert.True(fail.HasFlag(V3FailReason.DevHoldingHigh));
        Assert.Equal(7, score); // 10 - 3 (dev high) — top10 a whale skip pri fresh
    }

    [Fact]
    public void FreshPhase_BondingCurveStuck_AppliesPenalty()
    {
        // BC > 80% = stuck flag platí v obou phase
        var score = Score(top10: 5m, dev: 0m, bc: 90m, whale: 0m, out var fail);
        Assert.True(fail.HasFlag(V3FailReason.BondingCurveStuck));
        Assert.Equal(8, score); // 10 - 2 (BC stuck) — top10/whale skip pri fresh
    }

    [Fact]
    public void HardBoundary_Bc50_IsMaturePhase()
    {
        // BC = 50% (exactly threshold, > 50 je fresh; 50 sama je mature)
        // Pri threshold 50, BC=50% NENI fresh (jen ostre vetsi).
        var score = Score(top10: 80m, dev: 0m, bc: 50m, whale: 0m, out var fail);
        Assert.True(fail.HasFlag(V3FailReason.Top10ConcentrationExtreme));
        Assert.Equal(7, score); // 10 - 3 (extreme top10) — mature
    }

    [Fact]
    public void HardBoundary_Bc51_IsFreshPhase()
    {
        // BC = 51% > 50 → fresh
        var score = Score(top10: 80m, dev: 0m, bc: 51m, whale: 0m, out _);
        Assert.Equal(10, score); // top10 skip pri fresh
    }
}
