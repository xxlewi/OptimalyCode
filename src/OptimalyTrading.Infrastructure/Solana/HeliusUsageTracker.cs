using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Singleton tracker. Track() je hot-path (lock-free dict), Flush() každých 60s
/// agreguje do DB s upsert per (BucketHour, Source).
/// </summary>
public sealed class HeliusUsageTracker : IHeliusUsageTracker
{
    private readonly ConcurrentDictionary<string, BucketCounter> _buckets = new();
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<HeliusUsageTracker> _logger;

    public HeliusUsageTracker(IServiceScopeFactory scopeFactory, ILogger<HeliusUsageTracker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    private sealed class BucketCounter
    {
        public long Calls;
        public long Errors;
    }

    public void Track(string source, bool isError)
    {
        var counter = _buckets.GetOrAdd(source, _ => new BucketCounter());
        Interlocked.Increment(ref counter.Calls);
        if (isError) Interlocked.Increment(ref counter.Errors);
    }

    public IReadOnlyDictionary<string, long> GetSnapshot()
    {
        return _buckets.ToDictionary(kv => kv.Key, kv => Interlocked.Read(ref kv.Value.Calls));
    }

    public async Task<long> GetTodayUsageAsync(CancellationToken ct = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var midnight = DateTime.SpecifyKind(DateTime.UtcNow.Date, DateTimeKind.Utc);
        var dbSum = await db.HeliusApiUsage
            .Where(x => x.BucketAtUtc >= midnight)
            .SumAsync(x => (long)x.CallCount, ct);
        var inMem = _buckets.Sum(kv => Interlocked.Read(ref kv.Value.Calls));
        return dbSum + inMem;
    }

    public async Task<long> GetThisMonthUsageAsync(CancellationToken ct = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var now = DateTime.UtcNow;
        var monthStart = DateTime.SpecifyKind(new DateTime(now.Year, now.Month, 1), DateTimeKind.Utc);
        var dbSum = await db.HeliusApiUsage
            .Where(x => x.BucketAtUtc >= monthStart)
            .SumAsync(x => (long)x.CallCount, ct);
        var inMem = _buckets.Sum(kv => Interlocked.Read(ref kv.Value.Calls));
        return dbSum + inMem;
    }

    public async Task<IReadOnlyList<(string Source, long Count)>> GetBreakdownAsync(int hoursBack, CancellationToken ct = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var cutoff = DateTime.UtcNow.AddHours(-hoursBack);
        var rows = await db.HeliusApiUsage
            .Where(x => x.BucketAtUtc >= cutoff)
            .GroupBy(x => x.Source)
            .Select(g => new { Source = g.Key, Count = (long)g.Sum(x => x.CallCount) })
            .ToListAsync(ct);
        // Merge in-memory.
        var dict = rows.ToDictionary(r => r.Source, r => r.Count);
        foreach (var kv in _buckets)
        {
            var inMem = Interlocked.Read(ref kv.Value.Calls);
            if (inMem == 0) continue;
            dict[kv.Key] = dict.GetValueOrDefault(kv.Key) + inMem;
        }
        return dict.OrderByDescending(kv => kv.Value).Select(kv => (kv.Key, kv.Value)).ToList();
    }

    public async Task FlushAsync(CancellationToken ct = default)
    {
        // Snapshot + reset in-memory atomically.
        var snapshot = new Dictionary<string, (long calls, long errors)>();
        foreach (var (source, counter) in _buckets)
        {
            var calls = Interlocked.Exchange(ref counter.Calls, 0);
            var errors = Interlocked.Exchange(ref counter.Errors, 0);
            if (calls > 0) snapshot[source] = (calls, errors);
        }

        if (snapshot.Count == 0) return;

        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var nowUtc = DateTime.UtcNow;
        var hourBucket = new DateTime(
            nowUtc.Year, nowUtc.Month, nowUtc.Day,
            nowUtc.Hour, 0, 0, DateTimeKind.Utc);

        foreach (var (source, (calls, errors)) in snapshot)
        {
            // Upsert: pokud existuje row pro (bucket, source), inkrementuj. Jinak insert.
            var existing = await db.HeliusApiUsage
                .FirstOrDefaultAsync(x => x.BucketAtUtc == hourBucket && x.Source == source, ct);
            if (existing == null)
            {
                db.HeliusApiUsage.Add(new HeliusApiUsageEntity
                {
                    BucketAtUtc = hourBucket,
                    Source = source,
                    CallCount = (int)calls,
                    ErrorCount = (int)errors
                });
            }
            else
            {
                existing.CallCount += (int)calls;
                existing.ErrorCount += (int)errors;
            }
        }
        await db.SaveChangesAsync(ct);
        _logger.LogDebug("HeliusUsageTracker flushed {Count} sources to DB", snapshot.Count);
    }
}

/// <summary>HTTP DelegatingHandler — přepošle request, zaznamená do trackeru.</summary>
public sealed class HeliusUsageHandler : DelegatingHandler
{
    private readonly IHeliusUsageTracker _tracker;

    public HeliusUsageHandler(IHeliusUsageTracker tracker)
    {
        _tracker = tracker;
    }

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var source = request.Headers.TryGetValues("X-Helius-Source", out var v) ? v.FirstOrDefault() : null;
        source ??= HeliusUsageSource.Other;

        // Strip header before forwarding (Helius nepotřebuje znát naši attribution).
        request.Headers.Remove("X-Helius-Source");

        try
        {
            var response = await base.SendAsync(request, cancellationToken);
            _tracker.Track(source, isError: !response.IsSuccessStatusCode);
            return response;
        }
        catch
        {
            _tracker.Track(source, isError: true);
            throw;
        }
    }
}

/// <summary>Hosted service flushuje counter do DB každých 60s.</summary>
public sealed class HeliusUsageFlusher : Microsoft.Extensions.Hosting.BackgroundService
{
    private static readonly TimeSpan FlushInterval = TimeSpan.FromMinutes(1);
    private readonly IHeliusUsageTracker _tracker;
    private readonly ILogger<HeliusUsageFlusher> _logger;

    public HeliusUsageFlusher(IHeliusUsageTracker tracker, ILogger<HeliusUsageFlusher> logger)
    {
        _tracker = tracker;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("HeliusUsageFlusher starting, flush={Min}min", FlushInterval.TotalMinutes);
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await Task.Delay(FlushInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }

            try { await _tracker.FlushAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "Flush failed"); }
        }

        // Final flush při shutdownu.
        // Empty catch je intentional — proběhne při graceful shutdown, nemá smysl logovat.
        try { await _tracker.FlushAsync(CancellationToken.None); }
        catch (Exception ex) { _logger.LogDebug(ex, "Final flush on shutdown failed (non-critical)"); }
    }
}
