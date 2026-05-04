using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Self-seeder pro smart_wallets tabulku — když je prázdná, naplní z DB:
/// 1. Top dev wallets s V2 score >= 9 (experienced, profitable creators) → SmartMoney
/// 2. Top buyers (z token_trades) co opakovaně kupovali tokeny s pozdějším V4 score >= 7 → SmartMoney
///
/// Spustí se 1× při startup, idempotent (skip pokud už existují záznamy).
/// </summary>
public sealed class SmartWalletSeeder : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SmartWalletSeeder> _logger;

    public SmartWalletSeeder(IServiceScopeFactory scopeFactory, ILogger<SmartWalletSeeder> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Settle delay 30s — necháme V1/V2/V3 workery rozjet aby měli data k seed.
        try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); }
        catch (OperationCanceledException) { return; }

        try
        {
            using var scope = _scopeFactory.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();

            var existingCount = await db.SmartWallets.CountAsync(stoppingToken);
            if (existingCount > 0)
            {
                _logger.LogInformation("SmartWalletSeeder: {Count} wallets už v DB, skip seed", existingCount);
                return;
            }

            _logger.LogInformation("SmartWalletSeeder: starting initial seed from V2 winners");

            // Strategy 1: Top dev wallets s V2 score = 10 (max) — experienced, profitable.
            var devWinners = await db.V2DevWalletChecks
                .Where(c => c.Score == 10)
                .GroupBy(c => c.DevWallet)
                .Select(g => new { Address = g.Key, Count = g.Count() })
                .Where(x => x.Count >= 2) // wallet vystřídal aspoň 2× s V2=10
                .OrderByDescending(x => x.Count)
                .Take(20)
                .ToListAsync(stoppingToken);

            var seedList = devWinners.Select(d => new SmartWalletEntity
            {
                Address = d.Address,
                Label = $"V2-Winner ({d.Count}× score=10)",
                Category = (int)SmartWalletCategory.SmartMoney,
                Source = "self-derived from V2 score=10 winners",
                Notes = $"Auto-seeded — proven dev wallet ({d.Count} tokens with V2=10)",
                IsActive = true,
                AddedAtUtc = DateTime.UtcNow
            }).ToList();

            // Strategy 2: Top buyers — wallets co opakovaně kupovali tokeny co později měly V4 score >= 5.
            // (V4 ≥ 5 je realistic threshold, ≥7 by ještě nebyly v dev DB nashromážděné).
            var smartBuyerCutoff = DateTime.UtcNow.AddDays(-7);
            var v4Winners = await db.V4VelocityChecks
                .Where(c => c.Score >= 5 && c.CheckedAtUtc >= smartBuyerCutoff)
                .Select(c => c.Mint)
                .Distinct()
                .ToListAsync(stoppingToken);

            if (v4Winners.Count > 0)
            {
                var topBuyers = await db.TokenTrades
                    .Where(t => v4Winners.Contains(t.Mint) && t.TxType == "buy")
                    .GroupBy(t => t.TraderPublicKey)
                    .Select(g => new { Address = g.Key, BuyCount = g.Count() })
                    .Where(x => x.BuyCount >= 2) // buyer kupoval aspoň 2 winning tokens
                    .OrderByDescending(x => x.BuyCount)
                    .Take(15)
                    .ToListAsync(stoppingToken);

                // Filter out duplicate addresses already in devWinners
                var existingAddresses = seedList.Select(s => s.Address).ToHashSet();
                foreach (var buyer in topBuyers.Where(b => !existingAddresses.Contains(b.Address)))
                {
                    seedList.Add(new SmartWalletEntity
                    {
                        Address = buyer.Address,
                        Label = $"V4-Buyer ({buyer.BuyCount} winning tokens)",
                        Category = (int)SmartWalletCategory.SmartMoney,
                        Source = "self-derived from buying V4-passing tokens",
                        Notes = $"Auto-seeded — bought {buyer.BuyCount} tokens with V4 score≥5",
                        IsActive = true,
                        AddedAtUtc = DateTime.UtcNow
                    });
                }
            }

            if (seedList.Count == 0)
            {
                _logger.LogWarning("SmartWalletSeeder: no candidates found, leaving table empty (V5 will return score=0 + NoSmartActivity)");
                return;
            }

            db.SmartWallets.AddRange(seedList);
            await db.SaveChangesAsync(stoppingToken);

            _logger.LogInformation("SmartWalletSeeder: seeded {Count} smart wallets ({DevWinners} V2-winners + {Buyers} V4-buyers)",
                seedList.Count, devWinners.Count, seedList.Count - devWinners.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SmartWalletSeeder failed");
        }
    }
}
