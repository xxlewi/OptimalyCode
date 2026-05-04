using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Aplikační fasáda — kombinuje classifier (sync) + cached repo lookup.
/// State cache TTL 5 min: NarrativeRotationDetector běží 30 min, mezitím TokenProfileAggregator
/// (5 min tick) by jinak hammered DB. Cache invalidace přirozená přes TTL.
/// </summary>
public sealed class NarrativeService : INarrativeService
{
    private const string CacheKey = "narrative:latest";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(5);

    private readonly INarrativeClassifier _classifier;
    private readonly INarrativeRepository _repo;
    private readonly IMemoryCache _cache;
    private readonly ILogger<NarrativeService> _logger;

    public NarrativeService(
        INarrativeClassifier classifier,
        INarrativeRepository repo,
        IMemoryCache cache,
        ILogger<NarrativeService> logger)
    {
        _classifier = classifier;
        _repo = repo;
        _cache = cache;
        _logger = logger;
    }

    public async Task<(NarrativeCategory Category, decimal Multiplier)> GetMultiplierAsync(
        string name, string symbol, CancellationToken ct = default)
    {
        var category = _classifier.Classify(name ?? "", symbol ?? "");
        if (category == NarrativeCategory.None)
        {
            // Bez rozpoznané kategorie → neutral 1.0 (per docs: "Brand new narrative — no data → 1.0").
            return (NarrativeCategory.None, 1.0m);
        }

        var state = await GetCurrentStateAsync(ct);
        if (!state.TryGetValue((int)category, out var entry))
        {
            return (category, 1.0m);
        }

        return (category, entry.Multiplier);
    }

    public async Task<IReadOnlyDictionary<int, NarrativeStateEntity>> GetCurrentStateAsync(CancellationToken ct = default)
    {
        if (_cache.TryGetValue(CacheKey, out IReadOnlyDictionary<int, NarrativeStateEntity>? cached) && cached != null)
        {
            return cached;
        }

        var state = await _repo.GetLatestByCategoryAsync(ct);
        _cache.Set(CacheKey, state, CacheTtl);
        return state;
    }
}
