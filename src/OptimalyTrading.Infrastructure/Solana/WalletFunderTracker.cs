using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// WalletFunderTracker — periodicky tracks "kdo poslal počáteční SOL" pro každý wallet.
///
/// Source: Solana RPC getSignaturesForAddress + getTransaction → parse balance changes.
/// Use case: 3+ Developer wallets funded ze stejného source = literal coordinated rug ring.
///
/// Tradeoffs:
///   - 2 RPC calls per wallet (signatures + transaction)
///   - Track jen high-priority categories (Developer, Sniper) pro free tier budget
///   - Slow tick (6 hours) — funding pattern se nemění často
///   - Per-tick batch limit (50 wallets) — ne hammer Helius
/// </summary>
public sealed class WalletFunderTracker : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromHours(6);
    private const int BatchPerTick = 50;
    private const int RugRingMinSize = 3;
    private static readonly TimeSpan PerWalletDelay = TimeSpan.FromMilliseconds(500);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<WalletFunderTracker> _logger;

    public WalletFunderTracker(IServiceScopeFactory scopeFactory, ILogger<WalletFunderTracker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("WalletFunderTracker starting, tick={H}h, batch={N}/tick", TickInterval.TotalHours, BatchPerTick);

        // Initial settle — necháme NetworkBuilder doplnit Developers/Snipers nejdřív.
        try { await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await TrackAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "WalletFunderTracker tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task TrackAsync(CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var repo = scope.ServiceProvider.GetRequiredService<IWalletFunderRepository>();
        var walletQuery = scope.ServiceProvider.GetRequiredService<ISolanaWalletQuery>();

        // Priority: Developer (rug ring proof) > Sniper (bot operator detection).
        var devCategory = (int)SmartWalletCategory.Developer;
        var sniperCategory = (int)SmartWalletCategory.Sniper;

        var candidates = await db.SmartWallets
            .Where(sw => sw.IsActive && (sw.Category == devCategory || sw.Category == sniperCategory))
            .OrderBy(sw => sw.Category)  // Developer first
            .Select(sw => sw.Address)
            .ToListAsync(ct);

        if (candidates.Count == 0) return;

        var untracked = await repo.GetUntrackedWalletsAsync(candidates, ct);
        if (untracked.Count == 0)
        {
            _logger.LogInformation("WalletFunderTracker: all {Total} candidates already tracked", candidates.Count);
            // Run rug ring detection anyway s aktuálních dat.
            await DetectAndLogRugRingsAsync(repo, ct);
            return;
        }

        var batch = untracked.Take(BatchPerTick).ToList();
        _logger.LogInformation("WalletFunderTracker: tracking {Batch}/{Untracked} new wallets (total {Total} candidates)",
            batch.Count, untracked.Count, candidates.Count);

        int successCount = 0, failCount = 0;
        var now = DateTime.UtcNow;

        foreach (var wallet in batch)
        {
            if (ct.IsCancellationRequested) break;

            try
            {
                var info = await walletQuery.GetFunderAsync(wallet, ct);
                if (info != null)
                {
                    await repo.UpsertAsync(new WalletFunderEdgeEntity
                    {
                        FundedWallet = wallet,
                        FunderWallet = info.FunderAddress,
                        AmountSol = info.AmountSol,
                        FundedAtSlot = info.Slot,
                        FundedAtUtc = info.BlockTime.HasValue
                            ? DateTimeOffset.FromUnixTimeSeconds(info.BlockTime.Value).UtcDateTime
                            : null,
                        DiscoveredAtUtc = now
                    }, ct);
                    successCount++;
                }
                else
                {
                    // Track failure — abychom to znova nezkoušeli za 6h.
                    await repo.UpsertAsync(new WalletFunderEdgeEntity
                    {
                        FundedWallet = wallet,
                        FunderWallet = "",
                        AmountSol = 0m,
                        DiscoveredAtUtc = now,
                        Error = "no incoming SOL transfer found"
                    }, ct);
                    failCount++;
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Funder lookup failed pro wallet {W}", wallet);
                failCount++;
            }

            // Rate limit (~2 wallets / sec → 3.6K wallets/hour).
            try { await Task.Delay(PerWalletDelay, ct); } catch { break; }
        }

        await DetectAndLogRugRingsAsync(repo, ct);

        sw.Stop();
        _logger.LogInformation(
            "WalletFunderTracker done: {Success} success, {Fail} fail, dur={Dur}ms",
            successCount, failCount, sw.ElapsedMilliseconds);
    }

    private async Task DetectAndLogRugRingsAsync(IWalletFunderRepository repo, CancellationToken ct)
    {
        var rings = await repo.DetectRugRingFundersAsync(RugRingMinSize, ct);
        if (rings.Count == 0)
        {
            _logger.LogInformation("Rug ring detection: 0 funders found s ≥{Min} Developer recipients", RugRingMinSize);
            return;
        }

        foreach (var (funder, count) in rings.OrderByDescending(r => r.Value).Take(10))
        {
            _logger.LogWarning("⚠ RUG RING DETECTED: funder {Funder} financoval {Count} Developer wallets",
                ShortAddr(funder), count);
        }
    }

    private static string ShortAddr(string a) => a.Length > 8 ? a[..4] + "…" + a[^4..] : a;
}
