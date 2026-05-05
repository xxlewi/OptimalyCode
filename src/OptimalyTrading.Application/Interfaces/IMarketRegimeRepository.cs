using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

public interface IMarketRegimeRepository
{
    /// <summary>Insert nový snapshot. Snapshots jsou append-only (žádný upsert).</summary>
    Task AddAsync(MarketRegimeSnapshotEntity entity, CancellationToken ct = default);

    /// <summary>Nejnovější snapshot pro dané okno (1/6/24/168). Null pokud žádný neexistuje.</summary>
    Task<MarketRegimeSnapshotEntity?> GetLatestAsync(int windowHours, CancellationToken ct = default);

    /// <summary>Snapshots pro window přes čas (pro UI timeline charts).</summary>
    Task<IReadOnlyList<MarketRegimeSnapshotEntity>> GetTimelineAsync(int windowHours, DateTime sinceUtc, CancellationToken ct = default);
}
