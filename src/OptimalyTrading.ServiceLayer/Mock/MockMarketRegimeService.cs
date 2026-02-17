using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockMarketRegimeService : IMarketRegimeService
{
    public Task<MarketRegime?> GetCurrentRegimeAsync(CancellationToken ct = default)
    {
        return Task.FromResult<MarketRegime?>(null);
    }

    public Task<List<SectorPerformance>> GetSectorsAsync(CancellationToken ct = default)
    {
        return Task.FromResult(new List<SectorPerformance>());
    }
}
