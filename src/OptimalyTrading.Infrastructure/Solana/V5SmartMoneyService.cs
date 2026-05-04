using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// V5 Smart Money score 0-10.
///
/// Logic: pro daný mint zjistíme distinct buyers v token_trades a porovnáme proti
/// známým smart wallets (KOL/Whale/SmartMoney/Sniper/Developer). Score = sum vah
/// per category + cluster bonusy:
///   - Sniper buy: +1 (early ale risky)
///   - KOL buy: +2 (audience signal)
///   - Whale buy: +3 (capital signal)
///   - SmartMoney buy: +3 (proven track record)
///   - 2+ smart buyers: +2 (cluster — confirmation)
///   - 3+ smart buyers: +3 (strong cluster, nahrazuje 2+ bonus)
///   - Developer detected: -3 (rugger / serial)
///
/// Score guards: pokud DB query selže, score=0 + Exception flag.
/// </summary>
public sealed class V5SmartMoneyService : IV5SmartMoneyService
{
    private readonly TradingDbContext _db;
    private readonly ISmartWalletRepository _smartRepo;
    private readonly ILogger<V5SmartMoneyService> _logger;

    public V5SmartMoneyService(
        TradingDbContext db,
        ISmartWalletRepository smartRepo,
        ILogger<V5SmartMoneyService> logger)
    {
        _db = db;
        _smartRepo = smartRepo;
        _logger = logger;
    }

    public async Task<V5SmartMoneyCheckResult> CheckAsync(string mint, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var signal = V5Signal.None;

        try
        {
            // 1) Načti smart wallets (cached map address → entity).
            var smartMap = await _smartRepo.GetActiveMapAsync(ct);
            if (smartMap.Count == 0)
            {
                // No smart wallets defined — score 0, ne fail.
                return new V5SmartMoneyCheckResult
                {
                    Mint = mint,
                    Score = 0,
                    Signal = V5Signal.NoSmartActivity,
                    Notes = "no smart wallets in DB",
                    DurationMs = (int)sw.ElapsedMilliseconds
                };
            }

            // 2) Najdi distinct buyers tohoto tokenu z token_trades.
            // Filter: jen buy txType, distinct po TraderPublicKey.
            var distinctBuyers = await _db.TokenTrades
                .Where(t => t.Mint == mint && t.TxType == "buy")
                .Select(t => t.TraderPublicKey)
                .Distinct()
                .ToListAsync(ct);

            // 3) Match proti smart map (O(N+M) přes hash lookup).
            var smartHits = distinctBuyers
                .Where(b => smartMap.ContainsKey(b))
                .Select(b => smartMap[b])
                .ToList();

            // 4) Kategorizuj.
            var kolBuys = smartHits.Count(s => s.Category == (int)SmartWalletCategory.Kol);
            var whaleBuys = smartHits.Count(s => s.Category == (int)SmartWalletCategory.Whale);
            var smartMoneyBuys = smartHits.Count(s => s.Category == (int)SmartWalletCategory.SmartMoney);
            var sniperBuys = smartHits.Count(s => s.Category == (int)SmartWalletCategory.Sniper);
            var devFlags = smartHits.Count(s => s.Category == (int)SmartWalletCategory.Developer);

            var totalSmart = kolBuys + whaleBuys + smartMoneyBuys + sniperBuys; // bez Developer

            var score = CalculateScore(kolBuys, whaleBuys, smartMoneyBuys, sniperBuys, devFlags, ref signal);

            sw.Stop();

            // 5) Update LastSeen pro hits (asynchronně, fire-and-forget).
            foreach (var hit in smartHits)
            {
                _ = _smartRepo.UpdateLastSeenAsync(hit.Address, DateTime.UtcNow, CancellationToken.None);
            }

            return new V5SmartMoneyCheckResult
            {
                Mint = mint,
                KolBuysCount = kolBuys,
                WhaleBuysCount = whaleBuys,
                SmartMoneyBuysCount = smartMoneyBuys,
                SniperBuysCount = sniperBuys,
                DeveloperFlagsCount = devFlags,
                TotalSmartBuyers = totalSmart,
                Score = score,
                Signal = signal,
                DurationMs = (int)sw.ElapsedMilliseconds,
                SmartBuyerAddresses = smartHits.Select(h => h.Address).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "V5 check failed for mint {Mint}", mint);
            sw.Stop();
            return new V5SmartMoneyCheckResult
            {
                Mint = mint,
                Score = 0,
                Signal = V5Signal.Exception,
                Notes = $"exception: {ex.GetType().Name}",
                DurationMs = (int)sw.ElapsedMilliseconds
            };
        }
    }

    /// <summary>Pure score logic — testovatelná. Score 0-10 (clamped).</summary>
    internal static int CalculateScore(
        int kolBuys, int whaleBuys, int smartMoneyBuys, int sniperBuys, int devFlags,
        ref V5Signal signal)
    {
        var score = 0;
        var totalCount = kolBuys + whaleBuys + smartMoneyBuys + sniperBuys;

        // Per-category weights
        if (kolBuys > 0) { score += kolBuys * 2; signal |= V5Signal.KolBuying; }
        if (whaleBuys > 0) { score += whaleBuys * 3; signal |= V5Signal.WhaleBuying; }
        if (smartMoneyBuys > 0) { score += smartMoneyBuys * 3; signal |= V5Signal.SmartMoneyBuying; }
        if (sniperBuys > 0) { score += sniperBuys * 1; signal |= V5Signal.SniperBuying; }

        // Cluster bonus — 2+ unique smart buyers = silnější konfirmace.
        if (totalCount >= 3) { score += 3; signal |= V5Signal.StrongCluster; }
        else if (totalCount >= 2) { score += 2; signal |= V5Signal.Cluster; }

        // Developer detection — negativní signal (token od známého ruggera).
        if (devFlags > 0) { score -= devFlags * 3; signal |= V5Signal.KnownDeveloper; }

        // Pokud žádný smart hit a žádný dev flag → no activity.
        if (totalCount == 0 && devFlags == 0) signal |= V5Signal.NoSmartActivity;

        return Math.Clamp(score, 0, 10);
    }
}
