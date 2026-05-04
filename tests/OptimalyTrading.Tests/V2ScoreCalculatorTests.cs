using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Solana;

namespace OptimalyTrading.Tests;

public class V2ScoreCalculatorTests
{
    private static int Score(int total, int recent, int age, decimal sol, out V2FailReason fail)
    {
        fail = V2FailReason.None;
        return V2DevWalletService.CalculateScore(total, recent, age, sol, ref fail);
    }

    [Fact]
    public void IdealDev_FullScore()
    {
        // Experienced dev: 5 tokens lifetime, 1 recent, 90d old, 10 SOL
        var score = Score(5, 1, 90, 10m, out var fail);
        Assert.Equal(10, score);                  // base 10 + age bonus +1 + sol bonus +1, clamp 10
        Assert.Equal(V2FailReason.None, fail);
    }

    [Fact]
    public void SerialRuggerExtreme_HardPenalty()
    {
        // 60 lifetime tokens, 7 recent burst, brand new wallet, drained
        var score = Score(60, 7, 0, 0.05m, out var fail);
        // 10 -5 -3 -3 -1 = -2 → clamp 0
        Assert.Equal(0, score);
        Assert.True(fail.HasFlag(V2FailReason.SerialCreatorExtreme));
        Assert.True(fail.HasFlag(V2FailReason.BurstCreatorExtreme));
        Assert.True(fail.HasFlag(V2FailReason.BrandNewWallet));
        Assert.True(fail.HasFlag(V2FailReason.DrainedWallet));
    }

    [Fact]
    public void SerialHigh_MediumPenalty()
    {
        // 25 lifetime, 1 recent, 30d old, 1 SOL
        var score = Score(25, 1, 30, 1m, out var fail);
        Assert.Equal(7, score); // 10 - 3 = 7
        Assert.True(fail.HasFlag(V2FailReason.SerialCreatorHigh));
    }

    [Fact]
    public void Serial11to20_MildPenalty()
    {
        var score = Score(15, 1, 30, 1m, out var fail);
        Assert.Equal(9, score); // 10 - 1 = 9
        Assert.False(fail.HasFlag(V2FailReason.SerialCreatorHigh));
        Assert.False(fail.HasFlag(V2FailReason.SerialCreatorExtreme));
    }

    [Fact]
    public void BurstMild_MinusOne()
    {
        var score = Score(5, 3, 30, 1m, out var fail);
        Assert.Equal(9, score); // 10 - 1 = 9
        Assert.True(fail.HasFlag(V2FailReason.BurstCreatorMild));
    }

    [Fact]
    public void YoungWallet_MinusOne()
    {
        var score = Score(5, 1, 3, 1m, out var fail);
        Assert.Equal(9, score); // 10 - 1 = 9
        Assert.True(fail.HasFlag(V2FailReason.YoungWallet));
    }

    [Fact]
    public void OldExperiencedWallet_PlusOne()
    {
        // 5 tokens, 0 recent, 100d, 1 SOL
        var score = Score(5, 0, 100, 1m, out var fail);
        Assert.Equal(10, score); // 10 + 1 (age) → clamp 10
    }

    [Fact]
    public void HighSolBalance_PlusOne()
    {
        var score = Score(5, 0, 30, 10m, out var fail);
        Assert.Equal(10, score); // 10 + 1 (sol) → clamp 10
    }

    [Fact]
    public void Drained_MinusOne()
    {
        var score = Score(5, 0, 30, 0.05m, out var fail);
        Assert.Equal(9, score);
        Assert.True(fail.HasFlag(V2FailReason.DrainedWallet));
    }

    [Fact]
    public void UnknownAge_NoAgePenaltyOrBonus()
    {
        // walletAgeDays = -1 (RPC failed, neznáme)
        var score = Score(5, 0, -1, 1m, out var fail);
        Assert.Equal(10, score); // base 10, žádný penalty
    }

    [Fact]
    public void ScoreClampedToZero()
    {
        // 100 tokens, 10 recent, brand new, drained → super low
        var score = Score(100, 10, 0, 0m, out _);
        Assert.Equal(0, score);
    }

    [Fact]
    public void ScoreClampedToTen()
    {
        // 0 tokens, 0 recent, 365 days, 100 SOL → 10 + 1 + 1 = 12 → clamp 10
        var score = Score(0, 0, 365, 100m, out _);
        Assert.Equal(10, score);
    }
}
