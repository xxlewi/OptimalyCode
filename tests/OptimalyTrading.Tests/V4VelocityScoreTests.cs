using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

public class V4VelocityScoreTests
{
    private static int Score(decimal buySell, decimal tpm, decimal accel, decimal inflow, bool hasData, out V4Signal signal)
    {
        signal = V4Signal.None;
        return V4VelocityService.CalculateScore(buySell, tpm, accel, inflow, hasData, ref signal);
    }

    [Fact]
    public void NoData_ScoreZero_NoDataFlag()
    {
        var score = Score(buySell: 0m, tpm: 0m, accel: 0m, inflow: 0m, hasData: false, out var signal);
        Assert.Equal(0, score);
        Assert.True(signal.HasFlag(V4Signal.NoData));
    }

    [Fact]
    public void ExtremeBuyingPressure_PlusThree()
    {
        // ratio 6 → +3, ostatní neutral
        var score = Score(buySell: 6m, tpm: 5m, accel: 0.7m, inflow: 1m, hasData: true, out var signal);
        Assert.Equal(3, score);
        Assert.True(signal.HasFlag(V4Signal.ExtremeBuyingPressure));
    }

    [Fact]
    public void StrongBuyingPressure_PlusTwo()
    {
        var score = Score(buySell: 3m, tpm: 5m, accel: 0.7m, inflow: 1m, hasData: true, out var signal);
        Assert.Equal(2, score);
        Assert.True(signal.HasFlag(V4Signal.StrongBuyingPressure));
    }

    [Fact]
    public void MildBuyingPressure_PlusOne()
    {
        var score = Score(buySell: 1.3m, tpm: 5m, accel: 0.7m, inflow: 1m, hasData: true, out var signal);
        Assert.Equal(1, score);
        Assert.True(signal.HasFlag(V4Signal.MildBuyingPressure));
    }

    [Fact]
    public void SellingPressure_MinusTwo_ClampedZero()
    {
        // ratio 0.3 → -2, ostatní neutral, clamp [0,10]
        var score = Score(buySell: 0.3m, tpm: 5m, accel: 0.7m, inflow: 1m, hasData: true, out var signal);
        Assert.Equal(0, score); // -2 → clamp 0
        Assert.True(signal.HasFlag(V4Signal.SellingPressure));
    }

    [Fact]
    public void VeryActiveTrading_PlusTwo()
    {
        // tpm 25 → +2, ostatní neutral
        var score = Score(buySell: 1m, tpm: 25m, accel: 0.7m, inflow: 1m, hasData: true, out var signal);
        Assert.Equal(2, score);
        Assert.True(signal.HasFlag(V4Signal.VeryActiveTrading));
    }

    [Fact]
    public void ActiveTrading_PlusOne()
    {
        var score = Score(buySell: 1m, tpm: 12m, accel: 0.7m, inflow: 1m, hasData: true, out var signal);
        Assert.Equal(1, score);
        Assert.True(signal.HasFlag(V4Signal.ActiveTrading));
    }

    [Fact]
    public void DyingTrading_MinusTwo_ClampZero()
    {
        // tpm 0.5 → -2 (Dying)
        // accel a inflow musí být > 0 ale neutrální (mezi thresholdy) aby nedaly bonus/penalty
        var score = Score(buySell: 1m, tpm: 0.5m, accel: 0.7m, inflow: 1m, hasData: true, out var signal);
        Assert.Equal(0, score);
        Assert.True(signal.HasFlag(V4Signal.DyingTrading));
    }

    [Fact]
    public void AcceleratingMomentum_PlusTwo()
    {
        // accel 1.7 → +2, ostatní neutrální (tpm v [1,10), buySell v [1,1.2))
        var score = Score(buySell: 1m, tpm: 5m, accel: 1.7m, inflow: 1m, hasData: true, out var signal);
        Assert.Equal(2, score);
        Assert.True(signal.HasFlag(V4Signal.AcceleratingMomentum));
    }

    [Fact]
    public void GrowingMomentum_PlusOne()
    {
        var score = Score(buySell: 1m, tpm: 5m, accel: 1.2m, inflow: 1m, hasData: true, out var signal);
        Assert.Equal(1, score);
        Assert.True(signal.HasFlag(V4Signal.GrowingMomentum));
    }

    [Fact]
    public void DeceleratingMomentum_MinusTwo()
    {
        // accel 0.3 < 0.5 → -2, ale > 0 podmínka splněna
        var score = Score(buySell: 1m, tpm: 5m, accel: 0.3m, inflow: 1m, hasData: true, out var signal);
        Assert.Equal(0, score); // -2 → clamp 0
        Assert.True(signal.HasFlag(V4Signal.DeceleratingMomentum));
    }

    [Fact]
    public void AcceleratingInflow_PlusTwo()
    {
        // inflow 2.5 → +2, ostatní neutral
        var score = Score(buySell: 1m, tpm: 5m, accel: 0.7m, inflow: 2.5m, hasData: true, out var signal);
        Assert.Equal(2, score);
        Assert.True(signal.HasFlag(V4Signal.AcceleratingInflow));
    }

    [Fact]
    public void DecreasingInflow_MinusTwo()
    {
        // inflow 0.3 < 0.5 → -2 (>0 podmínka)
        var score = Score(buySell: 1m, tpm: 5m, accel: 0.7m, inflow: 0.3m, hasData: true, out var signal);
        Assert.Equal(0, score); // -2 → clamp 0
        Assert.True(signal.HasFlag(V4Signal.DecreasingInflow));
    }

    [Fact]
    public void PerfectStorm_MaxScore()
    {
        // Vše extreme bullish: ratio 10 (+3), tpm 30 (+2), accel 2 (+2), inflow 3 (+2) = 9
        var score = Score(buySell: 10m, tpm: 30m, accel: 2m, inflow: 3m, hasData: true, out var signal);
        Assert.Equal(9, score);
        Assert.True(signal.HasFlag(V4Signal.ExtremeBuyingPressure));
        Assert.True(signal.HasFlag(V4Signal.VeryActiveTrading));
        Assert.True(signal.HasFlag(V4Signal.AcceleratingMomentum));
        Assert.True(signal.HasFlag(V4Signal.AcceleratingInflow));
    }

    [Fact]
    public void WorstStorm_ClampedZero()
    {
        // Vše extreme bearish: ratio 0.2 (-2), tpm 0.3 (-2), accel 0.2 (-2), inflow 0.2 (-2) = -8 → clamp 0
        var score = Score(buySell: 0.2m, tpm: 0.3m, accel: 0.2m, inflow: 0.2m, hasData: true, out var signal);
        Assert.Equal(0, score);
        Assert.True(signal.HasFlag(V4Signal.SellingPressure));
        Assert.True(signal.HasFlag(V4Signal.DyingTrading));
        Assert.True(signal.HasFlag(V4Signal.DeceleratingMomentum));
        Assert.True(signal.HasFlag(V4Signal.DecreasingInflow));
    }

    [Fact]
    public void NeutralRanges_NoSignal_BaseScore()
    {
        // Vše v neutrálních pásmech (žádný bonus ani penalty)
        // ratio = 1.0 (mezi RatioSelling 0.5 a RatioMild 1.2 → žádný flag)
        // tpm = 5 (mezi Dying 1 a Active 10)
        // accel = 0.7 (mezi Decelerating 0.5 a Growing 1.0)
        // inflow = 1.0 (mezi Weak 0.5 a Strong 2.0)
        var score = Score(buySell: 1m, tpm: 5m, accel: 0.7m, inflow: 1m, hasData: true, out var signal);
        Assert.Equal(0, score);
        Assert.Equal(V4Signal.None, signal);
    }

    [Fact]
    public void ZeroAccel_NotPenalized()
    {
        // accel = 0 (žádné 1m buyers) → SHOULD NOT trigger Decelerating (> 0 guard)
        var score = Score(buySell: 1m, tpm: 5m, accel: 0m, inflow: 1m, hasData: true, out var signal);
        Assert.False(signal.HasFlag(V4Signal.DeceleratingMomentum));
    }

    [Fact]
    public void ZeroInflow_NotPenalized()
    {
        // inflow = 0 → guard > 0 brání falešné penalty
        var score = Score(buySell: 1m, tpm: 5m, accel: 0.7m, inflow: 0m, hasData: true, out var signal);
        Assert.False(signal.HasFlag(V4Signal.DecreasingInflow));
    }

    [Fact]
    public void ZeroSelling_RatioInfinity_NotPenalized()
    {
        // buySell = 999 (sell=0 case) → ExtremeBuyingPressure
        var score = Score(buySell: 999m, tpm: 5m, accel: 0.7m, inflow: 1m, hasData: true, out var signal);
        Assert.True(signal.HasFlag(V4Signal.ExtremeBuyingPressure));
        Assert.False(signal.HasFlag(V4Signal.SellingPressure));
    }
}
