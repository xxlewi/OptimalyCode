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

    // === Vlna 1 hardening tests ===

    private static int ScoreV2(decimal buySell, decimal tpm, decimal accel, decimal inflow,
        decimal totalBuySol, int tradeCount, bool consistent, out V4Signal signal)
    {
        signal = V4Signal.None;
        return V4VelocityService.CalculateScore(buySell, tpm, accel, inflow, totalBuySol, tradeCount, consistent, ref signal, new V4ScoreThresholds());
    }

    [Fact]
    public void MicroVolume_DenyBuyBonus_PenaltyMinusOne()
    {
        // 0.1 SOL total buy < 0.5 (default MicroVolumeBuySolMax) → MicroVolume flag
        // buy/sell 6 by jinak dal +3 Extreme, ale micro = no buy bonus
        // tpm 5 neutral, accel/inflow neutral
        // Score: -1 (micro) + 0 (no buy bonus) = -1 → clamp 0
        var score = ScoreV2(buySell: 6m, tpm: 5m, accel: 0.7m, inflow: 1m,
            totalBuySol: 0.1m, tradeCount: 10, consistent: false, out var signal);
        Assert.Equal(0, score);
        Assert.True(signal.HasFlag(V4Signal.MicroVolume));
        Assert.False(signal.HasFlag(V4Signal.ExtremeBuyingPressure));
    }

    [Fact]
    public void HighVolume_PlusOneBonus()
    {
        // 10 SOL total buy >= 5 (HighVolumeBuySolMin) → HighVolume +1
        var score = ScoreV2(buySell: 1m, tpm: 5m, accel: 0.7m, inflow: 1m,
            totalBuySol: 10m, tradeCount: 10, consistent: false, out var signal);
        Assert.Equal(1, score);
        Assert.True(signal.HasFlag(V4Signal.HighVolume));
    }

    [Fact]
    public void InsufficientData_AccelerationIgnored()
    {
        // tradeCount 3 < 5 (MinTradesForSignificance) → InsufficientData flag
        // accel 5.0 by dal +2 Strong, ale ignored
        var score = ScoreV2(buySell: 1m, tpm: 5m, accel: 5m, inflow: 1m,
            totalBuySol: 1m, tradeCount: 3, consistent: false, out var signal);
        Assert.True(signal.HasFlag(V4Signal.InsufficientData));
        Assert.False(signal.HasFlag(V4Signal.AcceleratingMomentum));
    }

    [Fact]
    public void SufficientData_AccelerationApplied()
    {
        // tradeCount 5 >= 5 → InsufficientData NOT raised, accel applied
        var score = ScoreV2(buySell: 1m, tpm: 5m, accel: 2m, inflow: 1m,
            totalBuySol: 1m, tradeCount: 5, consistent: false, out var signal);
        Assert.False(signal.HasFlag(V4Signal.InsufficientData));
        Assert.True(signal.HasFlag(V4Signal.AcceleratingMomentum));
    }

    [Fact]
    public void ConsistentActivity_PlusOneBonus()
    {
        var score = ScoreV2(buySell: 1m, tpm: 5m, accel: 0.7m, inflow: 1m,
            totalBuySol: 1m, tradeCount: 10, consistent: true, out var signal);
        Assert.Equal(1, score);
        Assert.True(signal.HasFlag(V4Signal.ConsistentActivity));
    }

    [Fact]
    public void HighVolume_PlusConsistency_PlusBuyBonus_StrongScore()
    {
        // 10 SOL volume +1, ratio 3 strong +2, tpm 12 active +1, consistency +1 = 5
        var score = ScoreV2(buySell: 3m, tpm: 12m, accel: 0.7m, inflow: 1m,
            totalBuySol: 10m, tradeCount: 20, consistent: true, out var signal);
        Assert.Equal(5, score);
        Assert.True(signal.HasFlag(V4Signal.HighVolume));
        Assert.True(signal.HasFlag(V4Signal.StrongBuyingPressure));
        Assert.True(signal.HasFlag(V4Signal.ActiveTrading));
        Assert.True(signal.HasFlag(V4Signal.ConsistentActivity));
    }

    [Fact]
    public void MicroVolume_StillPenalizesSellingPressure()
    {
        // Mikro objem ale ratio 0.2 selling → -1 (micro) + -2 (selling) -2 (dying) = -5 → 0
        var score = ScoreV2(buySell: 0.2m, tpm: 0.5m, accel: 0.7m, inflow: 1m,
            totalBuySol: 0.05m, tradeCount: 10, consistent: false, out var signal);
        Assert.Equal(0, score);
        Assert.True(signal.HasFlag(V4Signal.MicroVolume));
        Assert.True(signal.HasFlag(V4Signal.SellingPressure));
        Assert.True(signal.HasFlag(V4Signal.DyingTrading));
    }

    [Fact]
    public void NoData_ZeroTrades_OverridesEverything()
    {
        var score = ScoreV2(buySell: 5m, tpm: 20m, accel: 5m, inflow: 5m,
            totalBuySol: 0m, tradeCount: 0, consistent: false, out var signal);
        Assert.Equal(0, score);
        Assert.True(signal.HasFlag(V4Signal.NoData));
        // Ostatní flagy se neset
        Assert.False(signal.HasFlag(V4Signal.ExtremeBuyingPressure));
    }

    // === Vlna 2 hardening — MarketCap-aware ===

    private static int ScoreV3(decimal buySell, decimal tpm, decimal accel, decimal inflow,
        decimal totalBuySol, int tradeCount, bool consistent, decimal marketCapSol, out V4Signal signal)
    {
        signal = V4Signal.None;
        return V4VelocityService.CalculateScore(buySell, tpm, accel, inflow, totalBuySol, tradeCount, consistent, marketCapSol, ref signal, new V4ScoreThresholds());
    }

    [Fact]
    public void OptimalMarketCap_PlusOneBonus()
    {
        // MC 100 SOL ∈ [30, 1000] → OptimalMarketCap +1
        var score = ScoreV3(buySell: 1m, tpm: 5m, accel: 0.7m, inflow: 1m,
            totalBuySol: 1m, tradeCount: 10, consistent: false, marketCapSol: 100m, out var signal);
        Assert.Equal(1, score);
        Assert.True(signal.HasFlag(V4Signal.OptimalMarketCap));
    }

    [Fact]
    public void LowMarketCap_NoBonus_FlagSet()
    {
        // MC 10 SOL < 30 → LowMarketCap flag, žádný bonus
        var score = ScoreV3(buySell: 1m, tpm: 5m, accel: 0.7m, inflow: 1m,
            totalBuySol: 1m, tradeCount: 10, consistent: false, marketCapSol: 10m, out var signal);
        Assert.Equal(0, score);
        Assert.True(signal.HasFlag(V4Signal.LowMarketCap));
        Assert.False(signal.HasFlag(V4Signal.OptimalMarketCap));
    }

    [Fact]
    public void HighMarketCap_NoBonus_FlagSet()
    {
        // MC 5000 SOL > 1000 → HighMarketCap flag, žádný bonus
        var score = ScoreV3(buySell: 1m, tpm: 5m, accel: 0.7m, inflow: 1m,
            totalBuySol: 1m, tradeCount: 10, consistent: false, marketCapSol: 5000m, out var signal);
        Assert.Equal(0, score);
        Assert.True(signal.HasFlag(V4Signal.HighMarketCap));
    }

    [Fact]
    public void ZeroMarketCap_NoFlag_NoBonus()
    {
        // MC 0 (chybějící data) → žádný flag aniž bonus
        var score = ScoreV3(buySell: 1m, tpm: 5m, accel: 0.7m, inflow: 1m,
            totalBuySol: 1m, tradeCount: 10, consistent: false, marketCapSol: 0m, out var signal);
        Assert.Equal(0, score);
        Assert.False(signal.HasFlag(V4Signal.OptimalMarketCap));
        Assert.False(signal.HasFlag(V4Signal.LowMarketCap));
        Assert.False(signal.HasFlag(V4Signal.HighMarketCap));
    }

    [Fact]
    public void PerfectStorm_AllBonuses_HighScore()
    {
        // High volume +1, optimal MC +1, ratio extreme +3, very active +2, accel strong +2, inflow strong +2, consistent +1 = 12 → clamp 10
        var score = ScoreV3(buySell: 6m, tpm: 25m, accel: 2m, inflow: 3m,
            totalBuySol: 10m, tradeCount: 50, consistent: true, marketCapSol: 200m, out var signal);
        Assert.Equal(10, score);
        Assert.True(signal.HasFlag(V4Signal.HighVolume));
        Assert.True(signal.HasFlag(V4Signal.OptimalMarketCap));
        Assert.True(signal.HasFlag(V4Signal.ExtremeBuyingPressure));
        Assert.True(signal.HasFlag(V4Signal.VeryActiveTrading));
        Assert.True(signal.HasFlag(V4Signal.AcceleratingMomentum));
        Assert.True(signal.HasFlag(V4Signal.AcceleratingInflow));
        Assert.True(signal.HasFlag(V4Signal.ConsistentActivity));
    }
}
