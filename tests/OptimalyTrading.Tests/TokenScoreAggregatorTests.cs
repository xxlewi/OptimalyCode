using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Tests;

/// <summary>
/// Sprint 3.7: Unit tests pro TokenScoreAggregator.
/// EF Core InMemory provider pro isolation. Nepoužívá Postgres-specific features
/// (TimescaleDB, jsonb) — testuje jen LINQ aggregation logiku.
/// </summary>
public class TokenScoreAggregatorTests
{
    private static TradingDbContext CreateContext() =>
        new TradingDbContext(new DbContextOptionsBuilder<TradingDbContext>()
            .UseInMemoryDatabase($"test-{Guid.NewGuid()}")
            .Options);

    [Fact]
    public async Task GetScoreSheet_NoData_ReturnsNull()
    {
        using var db = CreateContext();
        var aggregator = new TokenScoreAggregator(db);

        var result = await aggregator.GetScoreSheetAsync("UnknownMint");

        Assert.Null(result);
    }

    [Fact]
    public async Task GetScoreSheet_OnlyV1_ReturnsPartialSheet()
    {
        using var db = CreateContext();
        db.V1SecurityChecks.Add(new V1SecurityCheckEntity
        {
            Mint = "Mint1",
            BondingCurveKey = "BC",
            CheckedAtUtc = DateTime.UtcNow,
            PassedV1 = true,
            FailReasons = 0,
            DurationMs = 100
        });
        await db.SaveChangesAsync();

        var aggregator = new TokenScoreAggregator(db);
        var result = await aggregator.GetScoreSheetAsync("Mint1");

        Assert.NotNull(result);
        Assert.Equal(true, result.V1Passed);
        Assert.Null(result.V2Score);
        Assert.Null(result.V3Score);
    }

    [Fact]
    public async Task GetScoreSheet_AllPhases_ReturnsCompleteSheet()
    {
        using var db = CreateContext();
        var now = DateTime.UtcNow;

        db.V1SecurityChecks.Add(new V1SecurityCheckEntity
        {
            Mint = "Mint1", BondingCurveKey = "BC", CheckedAtUtc = now, PassedV1 = true, DurationMs = 100
        });
        db.V2DevWalletChecks.Add(new V2DevWalletCheckEntity
        {
            Mint = "Mint1", DevWallet = "DevA", CheckedAtUtc = now, Score = 8, FailReasons = 0, DurationMs = 200
        });
        db.V3HoldersChecks.Add(new V3HoldersCheckEntity
        {
            Mint = "Mint1", DevWallet = "DevA", CheckedAtUtc = now, Score = 9, FailReasons = 0, DurationMs = 150
        });
        await db.SaveChangesAsync();

        var aggregator = new TokenScoreAggregator(db);
        var result = await aggregator.GetScoreSheetAsync("Mint1");

        Assert.NotNull(result);
        Assert.Equal("Mint1", result.Mint);
        Assert.Equal("DevA", result.DevWallet);
        Assert.Equal(true, result.V1Passed);
        Assert.Equal(8, result.V2Score);
        Assert.Equal(9, result.V3Score);
    }

    [Fact]
    public async Task GetScoreSheet_MultipleChecksPerMint_ReturnsLatest()
    {
        using var db = CreateContext();
        var older = DateTime.UtcNow.AddMinutes(-10);
        var newer = DateTime.UtcNow;

        // Starší V2 check (score 5)
        db.V2DevWalletChecks.Add(new V2DevWalletCheckEntity
        {
            Mint = "Mint1", DevWallet = "DevA", CheckedAtUtc = older, Score = 5, DurationMs = 200
        });
        // Novější V2 check (score 8) — měl by se vrátit
        db.V2DevWalletChecks.Add(new V2DevWalletCheckEntity
        {
            Mint = "Mint1", DevWallet = "DevA", CheckedAtUtc = newer, Score = 8, DurationMs = 200
        });
        await db.SaveChangesAsync();

        var aggregator = new TokenScoreAggregator(db);
        var result = await aggregator.GetScoreSheetAsync("Mint1");

        Assert.NotNull(result);
        Assert.Equal(8, result.V2Score); // novější
    }

    [Fact]
    public async Task GetScoreSheetsBatch_EmptyInput_ReturnsEmpty()
    {
        using var db = CreateContext();
        var aggregator = new TokenScoreAggregator(db);

        var result = await aggregator.GetScoreSheetsBatchAsync(Array.Empty<string>());

        Assert.Empty(result);
    }

    [Fact]
    public async Task GetScoreSheetsBatch_MultipleMints_ReturnsMap()
    {
        using var db = CreateContext();
        var now = DateTime.UtcNow;

        // Mint1: V1 + V2
        db.V1SecurityChecks.Add(new V1SecurityCheckEntity
        {
            Mint = "Mint1", BondingCurveKey = "BC1", CheckedAtUtc = now, PassedV1 = true, DurationMs = 100
        });
        db.V2DevWalletChecks.Add(new V2DevWalletCheckEntity
        {
            Mint = "Mint1", DevWallet = "DevA", CheckedAtUtc = now, Score = 9, DurationMs = 200
        });

        // Mint2: jen V3
        db.V3HoldersChecks.Add(new V3HoldersCheckEntity
        {
            Mint = "Mint2", DevWallet = "DevB", CheckedAtUtc = now, Score = 7, DurationMs = 150
        });

        // Mint3: nic v DB
        await db.SaveChangesAsync();

        var aggregator = new TokenScoreAggregator(db);
        var result = await aggregator.GetScoreSheetsBatchAsync(new[] { "Mint1", "Mint2", "Mint3" });

        Assert.Equal(2, result.Count); // Mint3 vynechán (žádná data)
        Assert.True(result.ContainsKey("Mint1"));
        Assert.True(result.ContainsKey("Mint2"));
        Assert.False(result.ContainsKey("Mint3"));

        Assert.Equal(true, result["Mint1"].V1Passed);
        Assert.Equal(9, result["Mint1"].V2Score);
        Assert.Null(result["Mint1"].V3Score);

        Assert.Equal(7, result["Mint2"].V3Score);
        Assert.Null(result["Mint2"].V1Passed);
    }
}
