using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Strategies;

/// <summary>
/// Phase 8.7 — sdílený filter pro fast-track strategie. Refuse signal pokud token už pumpnul
/// a klesá zpět (entry MC výrazně pod recent peak). Cluster wallets často honí post-pump
/// activity → strategy by koupila co někdo jiný teď prodává → instant trail-exit s -PnL.
///
/// Pravidlo: pokud existuje trade v posledních <see cref="LookbackMinutes"/> min se
/// MC ≥ entryMc / (1 - <see cref="MaxAllowedDrawdownFromPeak"/>), refuse.
///
/// Konkrétně default 0.15: pokud peak je o 17.6%+ nad entry (1 / (1 - 0.15) = 1.176×), reject.
/// To je odpovídá "currentní MC je o 15%+ pod peakem".
/// </summary>
public static class PostPumpFilter
{
    public const decimal MaxAllowedDrawdownFromPeak = 0.15m;
    public const int LookbackMinutes = 5;

    /// <summary>
    /// Zkontroluje zda mint nemá v posledních N minutách peak výrazně nad currentní MC.
    /// Returns true = OK (entry near or above recent peak).
    /// Returns false = REFUSE (already declining from peak, post-pump trap).
    /// </summary>
    public static async Task<bool> IsEntryNearRecentPeakAsync(
        TradingDbContext db,
        string mint,
        decimal entryMc,
        CancellationToken ct = default)
    {
        if (entryMc <= 0) return false;

        var since = DateTime.UtcNow.AddMinutes(-LookbackMinutes);
        var recentMaxMc = await db.TokenTrades
            .AsNoTracking()
            .Where(t => t.Mint == mint
                     && t.MarketCapSol > 0
                     && t.ReceivedAtUtc >= since)
            .Select(t => (decimal?)t.MarketCapSol)
            .MaxAsync(ct);

        if (recentMaxMc == null || recentMaxMc.Value <= 0) return true; // no recent data → assume fresh

        // Allow up to MaxAllowedDrawdownFromPeak under recent peak.
        var minAcceptableEntryMc = recentMaxMc.Value * (1m - MaxAllowedDrawdownFromPeak);
        return entryMc >= minAcceptableEntryMc;
    }
}
