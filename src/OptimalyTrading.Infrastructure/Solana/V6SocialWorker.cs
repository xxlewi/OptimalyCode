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
/// V6 Social worker — pro každý V3 PASS token zjistí social presence z DexScreener.
/// 60 req/min budget, batch 50/tick, tick 5 min.
/// </summary>
public sealed class V6SocialWorker : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan PerTokenDelay = TimeSpan.FromMilliseconds(1100);  // ~55 req/min < 60
    private const int BatchPerTick = 50;
    private const int MinV3Score = 5;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<V6SocialWorker> _logger;

    public V6SocialWorker(IServiceScopeFactory scopeFactory, ILogger<V6SocialWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("V6SocialWorker starting, tick={Min}min, batch={N}", TickInterval.TotalMinutes, BatchPerTick);
        try { await Task.Delay(TimeSpan.FromMinutes(2), stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await TickAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "V6SocialWorker tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var repo = scope.ServiceProvider.GetRequiredService<IV6SocialRepository>();
        var dex = scope.ServiceProvider.GetRequiredService<DexScreenerClient>();

        // Filter: V3 PASS recent.
        var since = DateTime.UtcNow.AddHours(-24);
        var candidates = await db.V3HoldersChecks
            .Where(c => c.Score >= MinV3Score && c.CheckedAtUtc >= since)
            .Select(c => c.Mint)
            .Distinct()
            .ToListAsync(ct);

        if (candidates.Count == 0) return;

        var untracked = await repo.GetUntrackedMintsAsync(candidates, ct);
        if (untracked.Count == 0) return;

        var batch = untracked.Take(BatchPerTick).ToList();
        _logger.LogInformation("V6SocialWorker: checking {Batch}/{Untracked} new tokens", batch.Count, untracked.Count);

        int withSocialCount = 0, noPairCount = 0;
        var now = DateTime.UtcNow;

        foreach (var mint in batch)
        {
            if (ct.IsCancellationRequested) break;

            var checkSw = System.Diagnostics.Stopwatch.StartNew();
            var info = await dex.GetTokenInfoAsync(mint, ct);
            checkSw.Stop();

            var (score, signal) = ComputeScore(info);
            if (info != null && info.HasPair && score > 0) withSocialCount++;
            else if (info == null || !info.HasPair) noPairCount++;

            await repo.AddAsync(new V6SocialCheckEntity
            {
                Mint = mint,
                CheckedAtUtc = now,
                TwitterUrl = info?.TwitterUrl,
                TelegramUrl = info?.TelegramUrl,
                WebsiteUrl = info?.WebsiteUrl,
                Labels = info?.Labels,
                HasDexScreenerPair = info?.HasPair ?? false,
                Volume24hUsd = info?.Volume24hUsd,
                Score = score,
                Signal = (int)signal,
                DurationMs = (int)checkSw.ElapsedMilliseconds
            }, ct);

            try { await Task.Delay(PerTokenDelay, ct); } catch { break; }
        }

        sw.Stop();
        _logger.LogInformation(
            "V6SocialWorker done: {Total} checked, {WithSocial} have social presence, {NoPair} no DEX pair, dur={Dur}ms",
            batch.Count, withSocialCount, noPairCount, sw.ElapsedMilliseconds);
    }

    /// <summary>
    /// Score 0-10 — kombinace validated social presence + reálné DexScreener metrics.
    /// V2 logic: priorita volume/liquidity (real attention) + validated socials (real handles).
    /// </summary>
    internal static (int score, V6Signal signal) ComputeScore(DexScreenerTokenInfo? info)
    {
        var signal = V6Signal.None;
        if (info == null || !info.HasPair)
        {
            signal |= V6Signal.DataUnavailable;
            return (0, signal);
        }

        int score = 0;
        int channels = 0;

        // === Validated social presence (parser už filtruje fake) ===
        if (!string.IsNullOrEmpty(info.TwitterUrl)) { score += 2; signal |= V6Signal.HasTwitter; channels++; }
        if (!string.IsNullOrEmpty(info.TelegramUrl)) { score += 2; signal |= V6Signal.HasTelegram; channels++; }
        if (!string.IsNullOrEmpty(info.WebsiteUrl)) { score += 2; signal |= V6Signal.HasWebsite; channels++; }
        if (channels >= 3) { score += 1; signal |= V6Signal.MultiChannel; }

        // === Volume tiers (real attention signal — primary V6 driver) ===
        if (info.Volume24hUsd is decimal v && v > 0)
        {
            if (v >= 100_000m) { score += 4; signal |= V6Signal.VolumeMainstream; }
            else if (v >= 50_000m) { score += 3; signal |= V6Signal.VolumeStrong; }
            else if (v >= 10_000m) { score += 2; signal |= V6Signal.VolumeNotable; }
            else if (v >= 1_000m) { score += 1; signal |= V6Signal.VolumeEarly; }
        }

        // === Liquidity floor (tradable signal) ===
        if (info.LiquidityUsd is decimal liq && liq >= 5_000m) { score += 1; signal |= V6Signal.Liquid; }

        // === Buy pressure (24h ratio) ===
        if (info.Buys24h > 0 && info.Sells24h > 0
            && (decimal)info.Buys24h / info.Sells24h >= 1.5m
            && info.Buys24h + info.Sells24h >= 20)  // statistical significance
        {
            score += 1;
            signal |= V6Signal.BuyPressure;
        }

        // === Price change 24h ===
        if (info.PriceChange24hPct is decimal pc)
        {
            if (pc >= 50m) { score += 1; signal |= V6Signal.Pumping; }
            else if (pc <= -50m) { score -= 2; signal |= V6Signal.Dumping; }
        }

        // === Verified labels ===
        if (!string.IsNullOrEmpty(info.Labels)) { score += 1; signal |= V6Signal.Verified; }

        // No-data marker pokud žádný signál.
        if (channels == 0 && (info.Volume24hUsd ?? 0m) < 1_000m) signal |= V6Signal.NoSocial;

        return (Math.Clamp(score, 0, 10), signal);
    }
}
