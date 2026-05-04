using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface INarrativeRepository
{
    /// <summary>Persist N rows (one per category) z jednoho computation cyklu.</summary>
    Task AddBatchAsync(IEnumerable<NarrativeStateEntity> states, CancellationToken ct = default);

    /// <summary>Latest row per category (Dictionary keyed by Category int) — pro fast multiplier lookup.</summary>
    Task<IReadOnlyDictionary<int, NarrativeStateEntity>> GetLatestByCategoryAsync(CancellationToken ct = default);

    /// <summary>Count rows since cutoff (health metric).</summary>
    Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);
}
