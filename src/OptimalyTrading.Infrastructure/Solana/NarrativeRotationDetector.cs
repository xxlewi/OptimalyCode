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
/// V7 Narrative Rotation detector — periodicky (30 min) spočítá volume + trend per category
/// a deriveuje lifecycle stage + multiplier (0.7-1.5).
///
/// Postup:
///  1. Join V4VelocityChecks (last 48h) ↔ PumpPortalCreateEvents (Name/Symbol)
///  2. Klasifikuj každý mint do NarrativeCategory (keyword match)
///  3. Per category: sum BuySol5m current 24h + previous 24h (24-48h ago)
///  4. TrendPct = (current - prev) / max(prev, eps)
///  5. Dominant = top category by current volume s positive trend (≥ 10% increase)
///  6. Lifecycle + multiplier:
///     - Dominant → Growth, 1.5×
///     - Top 2-3 s positive trend → Emergence, 1.3×
///     - Top s peak/flat → Peak, 1.0×
///     - Negative trend > -30% → Decline, 0.85×
///     - Low volume + sustained negative → Death, 0.7×
///  7. Persist N=8 rows (one per category) do narrative_states
///
/// Diff oproti static lookup: trend-aware (kapitál se přesouvá vlnami, ne lookup table).
/// </summary>
public sealed class NarrativeRotationDetector : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(3);
    // Pokud current volume < 10% dominanta a trend < -30% → Death (kategorie odepsaná).
    private const decimal DeathVolumeShareMax = 0.10m;
    private const decimal DeathTrendMax = -0.30m;
    // Dominant musí mít trend ≥ -10% (může mírně klesnout, pořád dominantní).
    private const decimal DominantTrendFloor = -0.10m;
    private const decimal DeclineTrendFloor = -0.30m;
    private const decimal RisingTrendFloor = 0.10m;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly INarrativeClassifier _classifier;
    private readonly ILogger<NarrativeRotationDetector> _logger;

    public NarrativeRotationDetector(
        IServiceScopeFactory scopeFactory,
        INarrativeClassifier classifier,
        ILogger<NarrativeRotationDetector> logger)
    {
        _scopeFactory = scopeFactory;
        _classifier = classifier;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("NarrativeRotationDetector starting, tick={Min}min", TickInterval.TotalMinutes);

        try { await Task.Delay(InitialDelay, stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await DetectAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "NarrativeRotationDetector tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task DetectAsync(CancellationToken ct)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var repo = scope.ServiceProvider.GetRequiredService<INarrativeRepository>();

        var now = DateTime.UtcNow;
        var current24hStart = now.AddHours(-24);
        var prev48hStart = now.AddHours(-48);

        // 1) V4 checks last 48h s buy volume info.
        var v4Rows = await db.V4VelocityChecks
            .Where(c => c.CheckedAtUtc >= prev48hStart && c.BuySol5m > 0m)
            .Select(c => new
            {
                c.Mint,
                c.CheckedAtUtc,
                c.BuySol5m,
                c.OutcomeStatus1h
            })
            .ToListAsync(ct);

        if (v4Rows.Count == 0)
        {
            _logger.LogInformation("NarrativeRotationDetector: žádné V4 checks za 48h, skip");
            return;
        }

        // 2) Mints → name/symbol pro klasifikaci.
        var distinctMints = v4Rows.Select(r => r.Mint).Distinct().ToList();
        var creators = await db.PumpPortalCreateEvents
            .Where(e => distinctMints.Contains(e.Mint))
            .GroupBy(e => e.Mint)
            .Select(g => new
            {
                Mint = g.Key,
                Name = g.First().Name,
                Symbol = g.First().Symbol
            })
            .ToDictionaryAsync(x => x.Mint, x => x, ct);

        // 3) Klasifikace per mint (cache pro opakované rows).
        var categoryByMint = new Dictionary<string, NarrativeCategory>(distinctMints.Count);
        foreach (var mint in distinctMints)
        {
            creators.TryGetValue(mint, out var info);
            categoryByMint[mint] = _classifier.Classify(info?.Name ?? "", info?.Symbol ?? "");
        }

        // 4) Aggregace per category.
        var aggregates = new Dictionary<NarrativeCategory, CategoryAggregate>();
        foreach (var row in v4Rows)
        {
            if (!categoryByMint.TryGetValue(row.Mint, out var category) || category == NarrativeCategory.None)
                continue;

            if (!aggregates.TryGetValue(category, out var agg))
            {
                agg = new CategoryAggregate();
                aggregates[category] = agg;
            }

            if (row.CheckedAtUtc >= current24hStart)
            {
                agg.Current24hSol += row.BuySol5m;
                agg.MintsCurrent.Add(row.Mint);
                if (row.OutcomeStatus1h == 1) agg.PumpCount24h++;
            }
            else
            {
                agg.Prev24hSol += row.BuySol5m;
            }
        }

        // 5) Sort categories by current volume DESC pro určení rank.
        var ranked = aggregates
            .Select(kv => new
            {
                Category = kv.Key,
                Agg = kv.Value,
                Trend = ComputeTrend(kv.Value.Current24hSol, kv.Value.Prev24hSol)
            })
            .OrderByDescending(x => x.Agg.Current24hSol)
            .ToList();

        // 6) Dominant detection — top category s rozumným trendem (ne hluboko v decline).
        var dominantCategory = ranked
            .FirstOrDefault(x => x.Trend >= DominantTrendFloor)?.Category;
        var dominantVolume = dominantCategory.HasValue
            ? aggregates[dominantCategory.Value].Current24hSol
            : 0m;

        // 7) Build entity rows pro VŠECH 8 known kategorií (i s 0 volume → Death).
        var states = new List<NarrativeStateEntity>(8);
        for (int catInt = 1; catInt <= 8; catInt++)
        {
            var category = (NarrativeCategory)catInt;
            aggregates.TryGetValue(category, out var agg);
            agg ??= new CategoryAggregate();

            var trendPct = ComputeTrend(agg.Current24hSol, agg.Prev24hSol);
            var (lifecycle, multiplier) = DeriveLifecycleAndMultiplier(
                category,
                agg.Current24hSol,
                trendPct,
                ranked.FindIndex(r => r.Category == category),
                dominantCategory,
                dominantVolume);

            states.Add(new NarrativeStateEntity
            {
                ComputedAtUtc = now,
                Category = (int)category,
                Volume24hSol = agg.Current24hSol,
                VolumePrev24hSol = agg.Prev24hSol,
                TrendPct = trendPct,
                TokenCount24h = agg.MintsCurrent.Count,
                PumpOutcomeCount24h = agg.PumpCount24h,
                Lifecycle = (int)lifecycle,
                IsDominant = dominantCategory == category,
                Multiplier = multiplier
            });
        }

        await repo.AddBatchAsync(states, ct);

        sw.Stop();

        var dominantState = states.FirstOrDefault(s => s.IsDominant);
        _logger.LogInformation(
            "NarrativeRotationDetector done: 8 categories persisted, dominant={Cat} vol={Vol:0.0} trend={T:+0.0%;-0.0%;0.0%} mult={M:0.00}, dur={Dur}ms",
            dominantState != null ? ((NarrativeCategory)dominantState.Category).ToString() : "none",
            dominantState?.Volume24hSol ?? 0m,
            dominantState?.TrendPct ?? 0m,
            dominantState?.Multiplier ?? 1.0m,
            sw.ElapsedMilliseconds);
    }

    private static decimal ComputeTrend(decimal current, decimal prev)
    {
        if (prev <= 0.001m) return current > 0 ? 1.0m : 0m;
        return (current - prev) / prev;
    }

    private static (NarrativeLifecycle, decimal) DeriveLifecycleAndMultiplier(
        NarrativeCategory category,
        decimal currentVolume,
        decimal trendPct,
        int rank,
        NarrativeCategory? dominantCategory,
        decimal dominantVolume)
    {
        // Death: relevantní jen pokud máme dominanta (jinak nemůžeme spočítat share).
        if (dominantCategory.HasValue && dominantVolume > 0)
        {
            var share = currentVolume / dominantVolume;
            if (share < DeathVolumeShareMax && trendPct <= DeathTrendMax)
                return (NarrativeLifecycle.Death, 0.7m);
        }

        // Dominant → Growth + 1.5×.
        if (dominantCategory == category)
            return (NarrativeLifecycle.Growth, 1.5m);

        // Top 2-3 s positive trend → Emergence/Growth, 1.3×.
        if (rank >= 0 && rank <= 2 && trendPct >= RisingTrendFloor)
            return (NarrativeLifecycle.Emergence, 1.3m);

        // Decline: trend < -30%.
        if (trendPct <= DeclineTrendFloor)
            return (NarrativeLifecycle.Decline, 0.85m);

        // Žádný outstanding signal → Peak/Neutral.
        return (NarrativeLifecycle.Peak, 1.0m);
    }

    private sealed class CategoryAggregate
    {
        public decimal Current24hSol;
        public decimal Prev24hSol;
        public int PumpCount24h;
        public HashSet<string> MintsCurrent { get; } = new();
    }
}
