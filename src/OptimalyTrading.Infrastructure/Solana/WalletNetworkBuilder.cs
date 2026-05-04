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
    private const int WhaleTopN = 100;
    private const decimal WhaleMinBuyVolumeSol = 50m;
    private const int SniperFirstN = 5;
    private const int SniperMinFirstBuys = 3;
    private const int SniperMinBurstWindows = 5; // bot pattern detection
    private const int SmartMoneyMinPerformanceScore = 50;
    private const decimal SmartMoneyMinWinRate = 0.3m;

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
        var perfRepo = scope.ServiceProvider.GetRequiredService<Application.Interfaces.IWalletPerformanceRepository>();

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var classified = new Dictionary<string, ClassifierEntry>();

        // Load wallet performance map for richer classification (Phase G-3).
        var perfMap = await perfRepo.GetMapAsync(ct);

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

        // === 2) Snipers — DUAL signal: first-5 buyer pattern OR high burst windows.
        //   Phase G-3: použij behavioral signál z WalletPerformance (burst detection)
        //   plus zachovat first-5 pattern (přesnější pro early bots).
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

        // Klasifikační kritéria pro Sniper:
        //   A) ≥ 3× first-5 buyer (consistent early-buy pattern)
        //   B) ≥ 5 burst windows (bot rapid-fire pattern z WalletPerformance)
        var sniperCandidates = sniperHits
            .Where(s => s.Value >= SniperMinFirstBuys)
            .Select(s => s.Key)
            .Union(perfMap.Values
                .Where(p => p.BurstWindowsCount >= SniperMinBurstWindows)
                .Select(p => p.Address))
            .ToHashSet();

        foreach (var addr in sniperCandidates)
        {
            if (classified.ContainsKey(addr)) continue; // dev má prioritu

            sniperHits.TryGetValue(addr, out var firstBuys);
            perfMap.TryGetValue(addr, out var perf);
            var bursts = perf?.BurstWindowsCount ?? 0;

            classified[addr] = new ClassifierEntry(
                Address: addr,
                Category: SmartWalletCategory.Sniper,
                Label: $"Sniper ({firstBuys} first-5, {bursts} bursts)",
                TokensCreatedCount: 0,
                BuyCount: perf?.BuyTxCount ?? 0,
                WinCount: perf?.WinningBuysCount ?? 0,
                TotalBuySolVolume: perf?.TotalBuySolVolume ?? 0m);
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

        // === 6) SmartMoney — Phase G-3: PerformanceScore ≥ 50 (composite metric).
        //   Compositem zahrnuje: win rate (50%) + sample size + hold pattern + time spread - bot penalty.
        //   Lepší než primitive ratio — chrání před bots s fake winrate.
        foreach (var perf in perfMap.Values
            .Where(p => p.PerformanceScore >= SmartMoneyMinPerformanceScore && p.WinRate >= SmartMoneyMinWinRate))
        {
            if (classified.ContainsKey(perf.Address)) continue; // Developer/Sniper/Whale priority

            classified[perf.Address] = new ClassifierEntry(
                Address: perf.Address,
                Category: SmartWalletCategory.SmartMoney,
                Label: $"Smart (perf={perf.PerformanceScore} winrate={perf.WinRate:0.0%}, {perf.WinningBuysCount}/{perf.BuyTxCount})",
                TokensCreatedCount: 0,
                BuyCount: perf.BuyTxCount,
                WinCount: perf.WinningBuysCount,
                TotalBuySolVolume: perf.TotalBuySolVolume);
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
