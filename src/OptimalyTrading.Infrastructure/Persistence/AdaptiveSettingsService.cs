using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

/// <summary>
/// Singleton service — drží in-memory cache aktuálních settings.
/// DB-backed read-through (60s TTL). Write-through invaliduje cache.
/// Bezpečné pro hot-path čtení v workers (lock-free ConcurrentDictionary).
/// </summary>
public sealed class AdaptiveSettingsService : IAdaptiveSettingsService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(60);
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new();
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AdaptiveSettingsService> _logger;

    public AdaptiveSettingsService(IServiceScopeFactory scopeFactory, ILogger<AdaptiveSettingsService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    private sealed record CacheEntry(decimal? Value, DateTime ExpiresAtUtc);

    public async Task<decimal> GetAsync(string key, decimal defaultValue, CancellationToken ct = default)
    {
        if (_cache.TryGetValue(key, out var entry) && DateTime.UtcNow < entry.ExpiresAtUtc)
        {
            return entry.Value ?? defaultValue;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var setting = await db.AdaptiveSettings.AsNoTracking().FirstOrDefaultAsync(x => x.Key == key, ct);

        // Manual override expired? Treat jako null (fallback).
        decimal? value = null;
        if (setting != null && (setting.ExpiresAtUtc == null || setting.ExpiresAtUtc > DateTime.UtcNow))
        {
            value = setting.Value;
        }

        _cache[key] = new CacheEntry(value, DateTime.UtcNow + CacheTtl);
        return value ?? defaultValue;
    }

    public decimal GetCached(string key, decimal defaultValue)
    {
        if (_cache.TryGetValue(key, out var entry) && DateTime.UtcNow < entry.ExpiresAtUtc)
        {
            return entry.Value ?? defaultValue;
        }
        // Cache miss = fallback. Zvažujeme tradeoff: synchronní DB call by blokoval hot path.
        // Race-condition tolerable — async GetAsync brzy refreshne cache.
        return defaultValue;
    }

    public async Task SetAsync(
        string key, decimal value, string source,
        string? rationale = null,
        long? regimeSnapshotId = null,
        int? sampleSize = null,
        int? rollingWindowHours = null,
        DateTime? expiresAtUtc = null,
        CancellationToken ct = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var existing = await db.AdaptiveSettings.FirstOrDefaultAsync(x => x.Key == key, ct);
        var oldValue = existing?.Value;
        var now = DateTime.UtcNow;

        // Phase 4 safeguard — kontrola bounds + rate limit (kromě "manual" které smí user override violate).
        if (source != "manual")
        {
            var (ok, reason) = Solana.AdaptiveSettingBounds.Validate(key, value, oldValue ?? value);
            if (!ok)
            {
                _logger.LogWarning("AdaptiveSetting {Key}: rejected (source={Source}, reason={Reason})",
                    key, source, reason);
                // Audit rejection bez aplikace.
                db.AdaptiveSettingHistory.Add(new AdaptiveSettingHistoryEntity
                {
                    Key = key,
                    OldValue = oldValue,
                    NewValue = value,
                    Source = "rejected",
                    ChangedAtUtc = now,
                    MarketRegimeSnapshotId = regimeSnapshotId,
                    Rationale = $"REJECTED: {reason}"
                });
                await db.SaveChangesAsync(ct);
                return;
            }
        }

        if (existing == null)
        {
            db.AdaptiveSettings.Add(new AdaptiveSettingEntity
            {
                Key = key,
                Value = value,
                Source = source,
                ComputedAtUtc = now,
                SampleSize = sampleSize,
                RollingWindowHours = rollingWindowHours,
                Notes = rationale,
                ExpiresAtUtc = expiresAtUtc
            });
        }
        else
        {
            existing.Value = value;
            existing.Source = source;
            existing.ComputedAtUtc = now;
            existing.SampleSize = sampleSize;
            existing.RollingWindowHours = rollingWindowHours;
            existing.Notes = rationale;
            existing.ExpiresAtUtc = expiresAtUtc;
        }

        db.AdaptiveSettingHistory.Add(new AdaptiveSettingHistoryEntity
        {
            Key = key,
            OldValue = oldValue,
            NewValue = value,
            Source = source,
            ChangedAtUtc = now,
            MarketRegimeSnapshotId = regimeSnapshotId,
            Rationale = rationale
        });

        await db.SaveChangesAsync(ct);

        // Invalidate cache.
        _cache[key] = new CacheEntry(value, now + CacheTtl);

        _logger.LogInformation("AdaptiveSetting {Key}: {Old} → {New} (source={Source}, sample={Sample})",
            key, oldValue, value, source, sampleSize);
    }

    public async Task ClearAsync(string key, CancellationToken ct = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var existing = await db.AdaptiveSettings.FirstOrDefaultAsync(x => x.Key == key, ct);
        if (existing == null) return;

        db.AdaptiveSettingHistory.Add(new AdaptiveSettingHistoryEntity
        {
            Key = key,
            OldValue = existing.Value,
            NewValue = 0m,
            Source = "cleared",
            ChangedAtUtc = DateTime.UtcNow,
            Rationale = "cleared by user / fallback to default"
        });
        db.AdaptiveSettings.Remove(existing);
        await db.SaveChangesAsync(ct);
        _cache.TryRemove(key, out _);
    }

    public async Task<IReadOnlyList<AdaptiveSettingEntity>> GetAllAsync(CancellationToken ct = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        return await db.AdaptiveSettings.AsNoTracking().OrderBy(x => x.Key).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AdaptiveSettingHistoryEntity>> GetHistoryAsync(string key, int limit = 50, CancellationToken ct = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        return await db.AdaptiveSettingHistory.AsNoTracking()
            .Where(x => x.Key == key)
            .OrderByDescending(x => x.ChangedAtUtc)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task RefreshCacheAsync(CancellationToken ct = default)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var all = await db.AdaptiveSettings.AsNoTracking().ToListAsync(ct);
        var now = DateTime.UtcNow;
        var expires = now + CacheTtl;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var s in all)
        {
            // Manual override expired? Treat jako null (fallback na default).
            decimal? value = (s.ExpiresAtUtc == null || s.ExpiresAtUtc > now) ? s.Value : null;
            _cache[s.Key] = new CacheEntry(value, expires);
            seen.Add(s.Key);
        }
        // Evict klíče co už nejsou v DB (po Clear).
        foreach (var k in _cache.Keys.ToList())
        {
            if (!seen.Contains(k)) _cache.TryRemove(k, out _);
        }
        _logger.LogInformation("AdaptiveSettings cache refreshed: {Count} entries", all.Count);
    }
}
