using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// V4 Velocity score (0-10).
///
/// Klíčový diff oproti V1-V3:
///  - V1-V3: jednorázový snapshot po V1 PASS
///  - V4: kontinuální monitoring (worker volá every 30s pro tracked mints)
///
/// Score logic je AGREGAČNÍ z token_trades hypertable:
///  - 5m window: trade count, buy/sell SOL, unique buyers/sellers, trades/min
///  - 1m window pro acceleration: porovnání 1m × 5 / 5m base
///  - Score = sum signals (base 0, max 10) — opačná logika než V1-V3
///
/// Score guards: NoData (žádné trades) → score 0 + NoData flag, ne false positive.
/// </summary>
public sealed class V4VelocityService : IV4VelocityService
{
    private readonly ITokenTradeRepository _tradeRepo;
    private readonly ILogger<V4VelocityService> _logger;
    private readonly V4ScoreThresholds _thresholds;

    public V4VelocityService(
        ITokenTradeRepository tradeRepo,
        ILogger<V4VelocityService> logger,
        IOptions<SolanaOptions> options)
    {
        _tradeRepo = tradeRepo;
        _logger = logger;
        _thresholds = options.Value.V4Thresholds;
    }

    public async Task<V4VelocityCheckResult> CheckAsync(string mint, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var signal = V4Signal.None;
        var notes = new List<string>();

        try
        {
            var now = DateTime.UtcNow;
            var window5m = now.AddMinutes(-5);
            var window1m = now.AddMinutes(-1);

            // 2 paralelni queries na trade repository (5m + 1m windows).
            var task5m = _tradeRepo.GetWindowMetricsAsync(mint, window5m, ct);
            var task1m = _tradeRepo.GetWindowMetricsAsync(mint, window1m, ct);
            await Task.WhenAll(task5m, task1m);

            var m5 = await task5m;
            var m1 = await task1m;

            if (m5.TradeCount == 0)
            {
                signal |= V4Signal.NoData;
                notes.Add("no trades in 5m window");
            }

            var buySellRatio = m5.SellSol > 0 ? m5.BuySol / m5.SellSol : (m5.BuySol > 0 ? 999m : 0m);
            var tradesPerMin = m5.TradeCount / 5m;

            // Acceleration: 1m × 5 vs 5m (normalizace na "rate per same window length").
            // Pokud 1m × 5 > 5m → momentum se zvyšuje (poslední minuta byla větší než průměr 5m).
            var buyerAcceleration = m5.UniqueBuyers > 0
                ? (decimal)m1.UniqueBuyers * 5m / m5.UniqueBuyers
                : 0m;

            var solInflowTrend = m5.BuySol > 0
                ? m1.BuySol * 5m / m5.BuySol
                : 0m;

            var score = CalculateScore(
                buySellRatio: buySellRatio,
                tradesPerMin: tradesPerMin,
                buyerAcceleration: buyerAcceleration,
                solInflowTrend: solInflowTrend,
                hasData: m5.TradeCount > 0,
                ref signal,
                _thresholds);

            sw.Stop();

            return new V4VelocityCheckResult
            {
                Mint = mint,
                TradeCount5m = m5.TradeCount,
                BuySol5m = m5.BuySol,
                SellSol5m = m5.SellSol,
                BuySellRatio5m = buySellRatio,
                UniqueBuyers5m = m5.UniqueBuyers,
                UniqueSellers5m = m5.UniqueSellers,
                TradesPerMinute5m = tradesPerMin,
                BuyerAcceleration = buyerAcceleration,
                SolInflowTrend = solInflowTrend,
                Score = score,
                Signal = signal,
                Notes = notes.Count > 0 ? string.Join("; ", notes) : null,
                DurationMs = (int)sw.ElapsedMilliseconds,
                CheckedAtUtc = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "V4 check failed for mint {Mint}", mint);
            sw.Stop();
            return new V4VelocityCheckResult
            {
                Mint = mint,
                Signal = signal | V4Signal.Exception,
                Notes = $"exception: {ex.GetType().Name}",
                DurationMs = (int)sw.ElapsedMilliseconds,
                Score = 0
            };
        }
    }

    /// <summary>
    /// Pure score logic. Vraci 0-10 (opacne nez V1-V3 — vic = lepsi momentum).
    /// hasData=false → vraci 0 + NoData flag (token bez tradů, neutral score).
    /// </summary>
    internal static int CalculateScore(
        decimal buySellRatio,
        decimal tradesPerMin,
        decimal buyerAcceleration,
        decimal solInflowTrend,
        bool hasData,
        ref V4Signal signal,
        V4ScoreThresholds t)
    {
        if (!hasData)
        {
            signal |= V4Signal.NoData;
            return 0;
        }

        var score = 0;

        // Buy/sell pressure
        if (buySellRatio >= t.RatioExtreme) { score += 3; signal |= V4Signal.ExtremeBuyingPressure; }
        else if (buySellRatio >= t.RatioStrong) { score += 2; signal |= V4Signal.StrongBuyingPressure; }
        else if (buySellRatio >= t.RatioMild) { score += 1; signal |= V4Signal.MildBuyingPressure; }
        else if (buySellRatio < t.RatioSelling && buySellRatio > 0) { score -= 2; signal |= V4Signal.SellingPressure; }

        // Trade frequency
        if (tradesPerMin >= t.TradesPerMinVeryActive) { score += 2; signal |= V4Signal.VeryActiveTrading; }
        else if (tradesPerMin >= t.TradesPerMinActive) { score += 1; signal |= V4Signal.ActiveTrading; }
        else if (tradesPerMin < t.TradesPerMinDying) { score -= 2; signal |= V4Signal.DyingTrading; }

        // Buyer acceleration
        if (buyerAcceleration >= t.AccelerationStrong) { score += 2; signal |= V4Signal.AcceleratingMomentum; }
        else if (buyerAcceleration >= t.AccelerationGrowing) { score += 1; signal |= V4Signal.GrowingMomentum; }
        else if (buyerAcceleration < t.AccelerationDecelerating && buyerAcceleration > 0) { score -= 2; signal |= V4Signal.DeceleratingMomentum; }

        // SOL inflow trend
        if (solInflowTrend >= t.InflowTrendStrong) { score += 2; signal |= V4Signal.AcceleratingInflow; }
        else if (solInflowTrend < t.InflowTrendWeak && solInflowTrend > 0) { score -= 2; signal |= V4Signal.DecreasingInflow; }

        return Math.Clamp(score, 0, 10);
    }

    /// <summary>Backward-compat overload bez thresholds (pro testy s default V4ScoreThresholds).</summary>
    internal static int CalculateScore(decimal buySellRatio, decimal tradesPerMin, decimal buyerAcceleration, decimal solInflowTrend, bool hasData, ref V4Signal signal) =>
        CalculateScore(buySellRatio, tradesPerMin, buyerAcceleration, solInflowTrend, hasData, ref signal, new V4ScoreThresholds());
}
