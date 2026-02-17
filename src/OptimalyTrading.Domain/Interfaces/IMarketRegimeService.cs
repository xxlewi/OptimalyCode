using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface IMarketRegimeService
{
    Task<MarketRegime?> GetCurrentRegimeAsync(CancellationToken ct = default);

    Task<List<SectorPerformance>> GetSectorsAsync(CancellationToken ct = default);
}
