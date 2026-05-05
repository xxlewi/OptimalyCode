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
    private readonly IV4VelocityRepository _v4Repo;
    private readonly ISmartWalletRepository _smartWalletRepo;
    private readonly ILogger<V4VelocityService> _logger;
    private readonly V4ScoreThresholds _thresholds;

    public V4VelocityService(
        ITokenTradeRepository tradeRepo,
        IV4VelocityRepository v4Repo,
        ISmartWalletRepository smartWalletRepo,
        ILogger<V4VelocityService> logger,
        IOptions<SolanaOptions> options)
    {
        _tradeRepo = tradeRepo;
        _v4Repo = v4Repo;
        _smartWalletRepo = smartWalletRepo;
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

            // Sekvenčně — DbContext není thread-safe (jeden scope = jeden context).
            var m5 = await _tradeRepo.GetWindowMetricsAsync(mint, window5m, ct);
            var m1 = await _tradeRepo.GetWindowMetricsAsync(mint, window1m, ct);

            if (m5.TradeCount == 0)
            {
                signal |= V4Signal.NoData;
                notes.Add("no trades in 5m window");
            }

            // MC fallback: pokud 5m okno je prázdné, zkusit poslední známé MC pro mint.
            // Bez fallback by 87% checků mělo MC=0 a propadlo z V4BacktestWorker poolu.
            var mcAtCheck = m5.LatestMarketCapSol;
            if (mcAtCheck == 0m)
            {
                mcAtCheck = await _tradeRepo.GetLastKnownMcAsync(mint, ct);
                if (mcAtCheck > 0m) notes.Add("mc fallback from last known");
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

            // ConsistentActivity check — tracked stably v posledních N minut.
            var consistencyWindow = now.AddMinutes(-_thresholds.ConsistencyWindowMinutes);
            var historicalChecks = await _v4Repo.CountChecksWithDataSinceAsync(mint, consistencyWindow, ct);
            var consistentActivity = historicalChecks >= _thresholds.ConsistencyMinChecks;

            // Phase C: Buyer identity breakdown — kdo kupuje?
            int smartCount = 0, whaleCount = 0, sniperCount = 0, devCount = 0;
            if (m5.UniqueBuyers > 0)
            {
                var buyers = await _tradeRepo.GetDistinctBuyersAsync(mint, window5m, ct);
                if (buyers.Count > 0)
                {
                    var smartMap = await _smartWalletRepo.GetActiveMapAsync(ct);
                    foreach (var addr in buyers)
                    {
                        if (smartMap.TryGetValue(addr, out var smartWallet))
                        {
                            switch ((SmartWalletCategory)smartWallet.Category)
                            {
                                case SmartWalletCategory.SmartMoney: smartCount++; break;
                                case SmartWalletCategory.Whale: whaleCount++; break;
                                case SmartWalletCategory.Sniper: sniperCount++; break;
                                case SmartWalletCategory.Developer: devCount++; break;
                            }
                        }
                    }
                }
            }

            var score = CalculateScore(
                buySellRatio: buySellRatio,
                tradesPerMin: tradesPerMin,
                buyerAcceleration: buyerAcceleration,
                solInflowTrend: solInflowTrend,
                totalBuySol: m5.BuySol,
                tradeCount: m5.TradeCount,
                consistentActivity: consistentActivity,
                marketCapSol: m5.LatestMarketCapSol,
                ref signal,
                _thresholds);

            // Phase C: identity adjustments + signal flags.
            var adjustedScore = score;
            if (smartCount >= 2) { adjustedScore += 2; signal |= V4Signal.SmartCluster; }
            if (devCount > 0) { adjustedScore -= 2; signal |= V4Signal.DeveloperBuying; }
            // Bot-dominated: pokud > 50% buyerů jsou snipers, discount momentum (-1).
            if (m5.UniqueBuyers > 0 && sniperCount * 2 > m5.UniqueBuyers)
            {
                adjustedScore -= 1;
                signal |= V4Signal.BotDominated;
            }

            // Phase 4 doc-compliant Liquidity Velocity adjustments:
            // "Lepší 5 velkých tradů než 100 malých"
            if (m5.AvgBuyTradeSizeSol > 0.5m) { adjustedScore += 2; signal |= V4Signal.WhaleAvgTradeSize; }
            else if (m5.AvgBuyTradeSizeSol >= 0.1m) { adjustedScore += 1; signal |= V4Signal.HealthyAvgTradeSize; }
            // dust trading (< 0.1 SOL avg) — žádný bonus, signal je v BotDominated nebo dying
            if (m5.BigTradesCount >= 3) { adjustedScore += 1; signal |= V4Signal.BigTradesPresent; }
            if (m5.WashTradingDetected) { adjustedScore -= 2; signal |= V4Signal.WashTrading; }

            adjustedScore = Math.Clamp(adjustedScore, 0, 10);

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
                Score = adjustedScore,
                Signal = signal,
                Notes = notes.Count > 0 ? string.Join("; ", notes) : null,
                DurationMs = (int)sw.ElapsedMilliseconds,
                CheckedAtUtc = DateTime.UtcNow,
                MarketCapSolAtCheck = mcAtCheck,
                SmartBuyersCount5m = smartCount,
                WhaleBuysCount5m = whaleCount,
                SniperBuyersCount5m = sniperCount,
                DeveloperBuyersCount5m = devCount,
                AvgBuyTradeSizeSol = m5.AvgBuyTradeSizeSol,
                BigTradesCount = m5.BigTradesCount,
                WashTradingDetected = m5.WashTradingDetected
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
    /// Pure score logic v2 (Vlna 1 hardening). Vraci 0-10.
    /// Klíčové guardy:
    /// - tradeCount=0 → 0 + NoData flag
    /// - totalBuySol < MicroVolumeBuySolMax → MicroVolume penalty, žádné buy bonus
    /// - totalBuySol &gt;= HighVolumeBuySolMin → HighVolume bonus +1
    /// - tradeCount &lt; MinTradesForSignificance → InsufficientData, accel/inflow se ignorují
    /// - consistentActivity → +1 (token konzistentně aktivní v tracking window)
    /// </summary>
    internal static int CalculateScore(
        decimal buySellRatio,
        decimal tradesPerMin,
        decimal buyerAcceleration,
        decimal solInflowTrend,
        decimal totalBuySol,
        int tradeCount,
        bool consistentActivity,
        decimal marketCapSol,
        ref V4Signal signal,
        V4ScoreThresholds t)
    {
        if (tradeCount == 0)
        {
            signal |= V4Signal.NoData;
            return 0;
        }

        var score = 0;

        // Volume context — určuje jestli buy bonus má smysl.
        var isMicroVolume = totalBuySol > 0 && totalBuySol < t.MicroVolumeBuySolMax;
        var isHighVolume = totalBuySol >= t.HighVolumeBuySolMin;
        if (isMicroVolume) { score -= 1; signal |= V4Signal.MicroVolume; }
        if (isHighVolume) { score += 1; signal |= V4Signal.HighVolume; }

        // Market cap context — sweet spot je 30-1000 SOL (post-snipe, pre-viral).
        if (marketCapSol > 0)
        {
            if (marketCapSol < t.OptimalMarketCapMinSol) signal |= V4Signal.LowMarketCap;
            else if (marketCapSol > t.OptimalMarketCapMaxSol) signal |= V4Signal.HighMarketCap;
            else { score += 1; signal |= V4Signal.OptimalMarketCap; }
        }

        // Statistical significance pro accel/inflow.
        var isSignificant = tradeCount >= t.MinTradesForSignificance;
        if (!isSignificant) signal |= V4Signal.InsufficientData;

        // Buy/sell pressure (buy bonus jen pokud volume není micro; selling pressure platí vždy).
        if (!isMicroVolume)
        {
            if (buySellRatio >= t.RatioExtreme) { score += 3; signal |= V4Signal.ExtremeBuyingPressure; }
            else if (buySellRatio >= t.RatioStrong) { score += 2; signal |= V4Signal.StrongBuyingPressure; }
            else if (buySellRatio >= t.RatioMild) { score += 1; signal |= V4Signal.MildBuyingPressure; }
        }
        if (buySellRatio < t.RatioSelling && buySellRatio > 0) { score -= 2; signal |= V4Signal.SellingPressure; }

        // Trade frequency (vždy aplikuje, nezávisí na volume).
        if (tradesPerMin >= t.TradesPerMinVeryActive) { score += 2; signal |= V4Signal.VeryActiveTrading; }
        else if (tradesPerMin >= t.TradesPerMinActive) { score += 1; signal |= V4Signal.ActiveTrading; }
        else if (tradesPerMin < t.TradesPerMinDying) { score -= 2; signal |= V4Signal.DyingTrading; }

        // Acceleration metrics se ignorují pokud nedostatek dat (statistical noise).
        if (isSignificant)
        {
            if (buyerAcceleration >= t.AccelerationStrong) { score += 2; signal |= V4Signal.AcceleratingMomentum; }
            else if (buyerAcceleration >= t.AccelerationGrowing) { score += 1; signal |= V4Signal.GrowingMomentum; }
            else if (buyerAcceleration < t.AccelerationDecelerating && buyerAcceleration > 0) { score -= 2; signal |= V4Signal.DeceleratingMomentum; }

            if (solInflowTrend >= t.InflowTrendStrong) { score += 2; signal |= V4Signal.AcceleratingInflow; }
            else if (solInflowTrend < t.InflowTrendWeak && solInflowTrend > 0) { score -= 2; signal |= V4Signal.DecreasingInflow; }
        }

        // Konzistentní aktivita = token nebyl 1× lucky spike, ale tracked stable.
        if (consistentActivity) { score += 1; signal |= V4Signal.ConsistentActivity; }

        return Math.Clamp(score, 0, 10);
    }

    /// <summary>Backward-compat overload bez nových param — default neutral MC (0 = no flag).</summary>
    internal static int CalculateScore(decimal buySellRatio, decimal tradesPerMin, decimal buyerAcceleration, decimal solInflowTrend, bool hasData, ref V4Signal signal) =>
        CalculateScore(buySellRatio, tradesPerMin, buyerAcceleration, solInflowTrend,
            totalBuySol: hasData ? 1m : 0m,
            tradeCount: hasData ? 10 : 0,
            consistentActivity: false,
            marketCapSol: 0m,
            ref signal, new V4ScoreThresholds());

    /// <summary>Backward-compat overload s thresholds.</summary>
    internal static int CalculateScore(decimal buySellRatio, decimal tradesPerMin, decimal buyerAcceleration, decimal solInflowTrend, bool hasData, ref V4Signal signal, V4ScoreThresholds t) =>
        CalculateScore(buySellRatio, tradesPerMin, buyerAcceleration, solInflowTrend,
            totalBuySol: hasData ? 1m : 0m,
            tradeCount: hasData ? 10 : 0,
            consistentActivity: false,
            marketCapSol: 0m,
            ref signal, t);

    /// <summary>Backward-compat overload pro Vlna 1 testy (bez MC).</summary>
    internal static int CalculateScore(decimal buySellRatio, decimal tradesPerMin, decimal buyerAcceleration, decimal solInflowTrend,
        decimal totalBuySol, int tradeCount, bool consistentActivity, ref V4Signal signal, V4ScoreThresholds t) =>
        CalculateScore(buySellRatio, tradesPerMin, buyerAcceleration, solInflowTrend,
            totalBuySol, tradeCount, consistentActivity, marketCapSol: 0m, ref signal, t);
}
