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
/// DecisionOutcomeRater — periodicky (10 min tick) prochází Pending decisions v decision_logs
/// a doplňuje peak multipliery (1h/4h/24h) z token_trades MarketCapSol.
///
/// Rating logika (per docs/01-DETEKCE/99-scoring-algoritmus.md):
///  - Action = Buy/StrongBuy + peak ≥ 2× → CorrectBuy (správně bychom byli koupili)
///  - Action = Buy/StrongBuy + peak &lt; 2× → FailedBuy (false positive)
///  - Action = Watch + peak ≥ 10× → MissedGem (na waitlistu, mělo se kupovat — kritická lekce)
///  - Action = Watch + peak &lt; 10× → CorrectSkip (správné drženo zpátky)
///
/// Final rating po 24h. Mezitím Rating zůstává Pending dokud nemáme 24h peak.
/// </summary>
public sealed class DecisionOutcomeRater : BackgroundService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan InitialDelay = TimeSpan.FromMinutes(5);
    private const int BatchSize = 50;

    // Decision je rated až když je dost staré pro 1h peak. Mladší = pending dokud nedozraje.
    private const int MinAgeMinutesForRating = 60;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DecisionOutcomeRater> _logger;

    public DecisionOutcomeRater(IServiceScopeFactory scopeFactory, ILogger<DecisionOutcomeRater> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("DecisionOutcomeRater starting, tick={Min}min", TickInterval.TotalMinutes);

        try { await Task.Delay(InitialDelay, stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await TickAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "DecisionOutcomeRater tick failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task TickAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var repo = scope.ServiceProvider.GetRequiredService<IDecisionLogRepository>();

        var pending = await repo.GetPendingForRatingAsync(MinAgeMinutesForRating, BatchSize, ct);
        if (pending.Count == 0) return;

        var now = DateTime.UtcNow;
        var rated = 0;

        foreach (var d in pending)
        {
            if (ct.IsCancellationRequested) break;

            // Pro každý peak okno spočítej max market cap z token_trades.
            var peak1h = d.PeakMultiplier1h ?? await ComputePeakAsync(db, d, TimeSpan.FromHours(1), now, ct);
            var peak4h = d.PeakMultiplier4h ?? await ComputePeakIfAgedAsync(db, d, TimeSpan.FromHours(4), now, ct);
            var peak24h = d.PeakMultiplier24h ?? await ComputePeakIfAgedAsync(db, d, TimeSpan.FromHours(24), now, ct);

            // Rating: finální až po 24h. Před tím orientačně z dosud naměřeného peaku.
            var bestPeak = Math.Max(Math.Max(peak1h ?? 0m, peak4h ?? 0m), peak24h ?? 0m);
            var ageHours = (now - d.DecidedAtUtc).TotalHours;

            int rating;
            if (ageHours < 24 && peak24h == null)
            {
                // Pokud už máme aspoň 1h peak ≥ 10×, můžeme klasifikovat dřív (gem se neztratí).
                rating = bestPeak >= 10m
                    ? RateForAction(d.Action, bestPeak)
                    : (int)DecisionRating.Pending;
            }
            else
            {
                rating = RateForAction(d.Action, bestPeak);
            }

            await repo.UpdateOutcomeAsync(d.Id, peak1h, peak4h, peak24h, rating, ct);
            rated++;
        }

        _logger.LogInformation("DecisionOutcomeRater: rated {Count} decisions (batch {Total} pending)", rated, pending.Count);
    }

    /// <summary>Peak v okně [decided, decided + window]. Null pokud žádné trades.</summary>
    private static async Task<decimal?> ComputePeakAsync(TradingDbContext db, DecisionLogEntity d, TimeSpan window, DateTime now, CancellationToken ct)
    {
        if (d.MarketCapSolAtDecision <= 0) return null;
        var windowEnd = d.DecidedAtUtc.Add(window);
        if (now < windowEnd) return null; // okno ještě neuzavřené

        var maxMc = await db.TokenTrades
            .Where(t => t.Mint == d.Mint && t.ReceivedAtUtc >= d.DecidedAtUtc && t.ReceivedAtUtc <= windowEnd && t.MarketCapSol > 0)
            .Select(t => t.MarketCapSol)
            .OrderByDescending(mc => mc)
            .FirstOrDefaultAsync(ct);

        if (maxMc <= 0) return null;
        return maxMc / d.MarketCapSolAtDecision;
    }

    private static Task<decimal?> ComputePeakIfAgedAsync(TradingDbContext db, DecisionLogEntity d, TimeSpan window, DateTime now, CancellationToken ct) =>
        ComputePeakAsync(db, d, window, now, ct);

    private static int RateForAction(int action, decimal bestPeak)
    {
        var act = (DecisionAction)action;
        return act switch
        {
            DecisionAction.StrongBuy or DecisionAction.Buy =>
                bestPeak >= 2m ? (int)DecisionRating.CorrectBuy : (int)DecisionRating.FailedBuy,
            DecisionAction.Watch =>
                bestPeak >= 10m ? (int)DecisionRating.MissedGem : (int)DecisionRating.CorrectSkip,
            _ => (int)DecisionRating.Pending
        };
    }
}
