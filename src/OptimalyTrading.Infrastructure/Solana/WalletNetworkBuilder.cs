using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// WalletNetworkBuilder — self-derive 4 wallet categories ze REÁLNÝCH on-chain dat.
/// Periodicky (30 min) přepočítá wallet profiles z naší databáze.
///
/// Nahrazuje SmartWalletSeeder (lookup-based, neefektivní). Místo statického
/// seznamu sleduje **síť tokenů**, identifikuje smart wallets z buyers V4 winners.
///
/// Categories:
///  - Developer: vytvořil 3+ tokenů (z pump_portal_create_events)
///  - Sniper: first-5 buyers per mint (rapid buy = bot pattern)
///  - SmartMoney: buyers V4 winners (Pump outcome) s win_rate >= 0.3, min 3 buys
///  - Whale: top 100 wallets dle total buy SOL volume
///  - (Unknown = Default — wallets bez kategorie nejsou v smart_wallets)
/// </summary>
public sealed class WalletNetworkBuilder : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(30);
    private const int DeveloperMinTokens = 3;
    private const int SmartMoneyMinBuys = 3;
    private const decimal SmartMoneyMinWinRate = 0.3m;
    private const int WhaleTopN = 100;
    private const decimal WhaleMinBuyVolumeSol = 50m;
    private const int SniperFirstN = 5;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WalletNetworkBuilder> _logger;

    public WalletNetworkBuilder(IServiceScopeFactory scopeFactory, ILogger<WalletNetworkBuilder> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("WalletNetworkBuilder starting, tick={Min}min", TickInterval.TotalMinutes);

        // Initial settle 1 min — necháme app načíst.
        try { await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await BuildAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "WalletNetworkBuilder tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task BuildAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var classified = new Dictionary<string, ClassifierEntry>();

        // === 1) Developers — wallets co vytvořily 3+ tokenů z pump_portal_create_events.
        var devs = await db.PumpPortalCreateEvents
            .GroupBy(e => e.TraderPublicKey)
            .Select(g => new { Address = g.Key, Count = g.Count() })
            .Where(x => x.Count >= DeveloperMinTokens)
            .ToListAsync(ct);

        foreach (var dev in devs)
        {
            classified[dev.Address] = new ClassifierEntry(
                Address: dev.Address,
                Category: SmartWalletCategory.Developer,
                Label: $"Developer ({dev.Count} tokens created)",
                TokensCreatedCount: dev.Count,
                BuyCount: 0, WinCount: 0, TotalBuySolVolume: 0m);
        }

        // === 2) Snipers — first 5 buyers per mint (rapid pattern).
        var sniperHits = new Dictionary<string, int>();
        var allMints = await db.TokenTrades
            .Where(t => t.TxType == "buy")
            .Select(t => t.Mint)
            .Distinct()
            .ToListAsync(ct);

        foreach (var mint in allMints)
        {
            var firstBuyers = await db.TokenTrades
                .Where(t => t.Mint == mint && t.TxType == "buy")
                .OrderBy(t => t.ReceivedAtUtc)
                .Select(t => t.TraderPublicKey)
                .Take(SniperFirstN)
                .ToListAsync(ct);

            foreach (var b in firstBuyers)
            {
                sniperHits.TryGetValue(b, out var c);
                sniperHits[b] = c + 1;
            }
        }

        // Sniper — wallet musí být first-5 v aspoň 3 mintech (consistent pattern).
        foreach (var (addr, count) in sniperHits.Where(s => s.Value >= 3))
        {
            if (classified.ContainsKey(addr)) continue; // dev má prioritu (worse signal)
            classified[addr] = new ClassifierEntry(
                Address: addr,
                Category: SmartWalletCategory.Sniper,
                Label: $"Sniper ({count} first-5 buys)",
                TokensCreatedCount: 0,
                BuyCount: 0, WinCount: 0, TotalBuySolVolume: 0m);
        }

        // === 3) Aggregate buy stats per wallet — pro Whale + SmartMoney.
        var buyStats = await db.TokenTrades
            .Where(t => t.TxType == "buy")
            .GroupBy(t => t.TraderPublicKey)
            .Select(g => new
            {
                Address = g.Key,
                BuyCount = g.Count(),
                TotalSol = g.Sum(t => t.SolAmount)
            })
            .ToListAsync(ct);

        // === 4) Win count per wallet — kolik kupů skončilo Pump (V4 outcome=1).
        // Get V4 winners (mints with Pump outcome).
        var v4Winners = await db.V4VelocityChecks
            .Where(c => c.OutcomeStatus1h == 1) // Pump
            .Select(c => c.Mint)
            .Distinct()
            .ToListAsync(ct);

        var winnerSet = v4Winners.ToHashSet();

        // Pro každého buyera spočítej kolik V4 winnerů koupil.
        var winStats = await db.TokenTrades
            .Where(t => t.TxType == "buy" && winnerSet.Contains(t.Mint))
            .GroupBy(t => new { t.TraderPublicKey, t.Mint })
            .Select(g => new { g.Key.TraderPublicKey, g.Key.Mint })
            .ToListAsync(ct);

        var winsByWallet = winStats
            .GroupBy(x => x.TraderPublicKey)
            .ToDictionary(g => g.Key, g => g.Count());

        // === 5) Whale — top N by buy volume, min threshold.
        var whales = buyStats
            .Where(b => b.TotalSol >= WhaleMinBuyVolumeSol)
            .OrderByDescending(b => b.TotalSol)
            .Take(WhaleTopN)
            .ToList();

        foreach (var w in whales)
        {
            if (classified.ContainsKey(w.Address)) continue;
            winsByWallet.TryGetValue(w.Address, out var wins);
            classified[w.Address] = new ClassifierEntry(
                Address: w.Address,
                Category: SmartWalletCategory.Whale,
                Label: $"Whale ({w.TotalSol:0} SOL volume)",
                TokensCreatedCount: 0,
                BuyCount: w.BuyCount, WinCount: wins, TotalBuySolVolume: w.TotalSol);
        }

        // === 6) SmartMoney — wallets co kupili V4 winners s win_rate >= 0.3, min 3 buys.
        foreach (var stat in buyStats)
        {
            if (classified.ContainsKey(stat.Address)) continue; // Developer/Sniper/Whale priority

            winsByWallet.TryGetValue(stat.Address, out var wins);
            if (stat.BuyCount < SmartMoneyMinBuys) continue;

            var winRate = (decimal)wins / stat.BuyCount;
            if (winRate < SmartMoneyMinWinRate) continue;

            classified[stat.Address] = new ClassifierEntry(
                Address: stat.Address,
                Category: SmartWalletCategory.SmartMoney,
                Label: $"Smart ({wins}/{stat.BuyCount} wins, {winRate:0.0%})",
                TokensCreatedCount: 0,
                BuyCount: stat.BuyCount, WinCount: wins, TotalBuySolVolume: stat.TotalSol);
        }

        // === 7) Upsert do smart_wallets (insert nové, update existující).
        var existing = await db.SmartWallets.ToDictionaryAsync(w => w.Address, w => w, ct);
        var now = DateTime.UtcNow;
        int inserted = 0, updated = 0, deactivated = 0;

        foreach (var (addr, entry) in classified)
        {
            if (existing.TryGetValue(addr, out var ent))
            {
                ent.Category = (int)entry.Category;
                ent.Label = entry.Label;
                ent.IsActive = true;
                ent.BuyCount = entry.BuyCount;
                ent.WinCount = entry.WinCount;
                ent.TokensCreatedCount = entry.TokensCreatedCount;
                ent.TotalBuySolVolume = entry.TotalBuySolVolume;
                updated++;
            }
            else
            {
                db.SmartWallets.Add(new SmartWalletEntity
                {
                    Address = addr,
                    Category = (int)entry.Category,
                    Label = entry.Label,
                    Source = "WalletNetworkBuilder (auto-derived)",
                    IsActive = true,
                    AddedAtUtc = now,
                    BuyCount = entry.BuyCount,
                    WinCount = entry.WinCount,
                    TokensCreatedCount = entry.TokensCreatedCount,
                    TotalBuySolVolume = entry.TotalBuySolVolume
                });
                inserted++;
            }
        }

        // Deactivate wallets co už nesplňují kritéria (např. V4 outcomes invalidated).
        foreach (var (addr, ent) in existing)
        {
            if (!classified.ContainsKey(addr) && ent.IsActive)
            {
                ent.IsActive = false;
                deactivated++;
            }
        }

        await db.SaveChangesAsync(ct);
        sw.Stop();

        var counts = classified.GroupBy(c => c.Value.Category)
            .ToDictionary(g => g.Key, g => g.Count());

        _logger.LogInformation(
            "WalletNetworkBuilder done: {Total} wallets ({Devs} devs, {Snipers} snipers, {Whales} whales, {Smart} smart) — +{Ins} new, ~{Upd} updated, -{Dea} deactivated, dur={Dur}ms",
            classified.Count,
            counts.GetValueOrDefault(SmartWalletCategory.Developer),
            counts.GetValueOrDefault(SmartWalletCategory.Sniper),
            counts.GetValueOrDefault(SmartWalletCategory.Whale),
            counts.GetValueOrDefault(SmartWalletCategory.SmartMoney),
            inserted, updated, deactivated, sw.ElapsedMilliseconds);
    }

    private sealed record ClassifierEntry(
        string Address,
        SmartWalletCategory Category,
        string Label,
        int TokensCreatedCount,
        int BuyCount,
        int WinCount,
        decimal TotalBuySolVolume);
}
