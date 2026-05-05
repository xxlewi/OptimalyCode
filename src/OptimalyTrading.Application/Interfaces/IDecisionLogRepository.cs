using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IDecisionLogRepository
{
    /// <summary>Idempotent insert — pokud už decision pro mint existuje, skip. Vrátí inserted entities (pro alert notifier).</summary>
    Task<IReadOnlyList<DecisionLogEntity>> InsertNewAsync(IEnumerable<DecisionLogEntity> decisions, CancellationToken ct = default);

    /// <summary>Update outcome (peak multipliers + rating) per existing decision.</summary>
    Task UpdateOutcomeAsync(long id, decimal? peak1h, decimal? peak4h, decimal? peak24h, int rating, CancellationToken ct = default);

    /// <summary>HashSet existujících mintů — pro skip filter v TokenProfileAggregator.</summary>
    Task<HashSet<string>> GetExistingMintsAsync(IEnumerable<string> mints, CancellationToken ct = default);

    /// <summary>Pending decisions starší než N minut, kde aspoň jeden peak je null.</summary>
    Task<IReadOnlyList<DecisionLogEntity>> GetPendingForRatingAsync(int minOlderThanMinutes, int max, CancellationToken ct = default);

    Task<IReadOnlyList<DecisionLogEntity>> GetRecentAsync(int max, CancellationToken ct = default);

    Task<int> CountAsync(CancellationToken ct = default);
    Task<int> CountSinceAsync(DateTime sinceUtc, CancellationToken ct = default);
    Task<(int correctBuy, int failedBuy, int correctSkip, int missedGem, int pending)> GetRatingDistributionAsync(int sinceHours, CancellationToken ct = default);
}
