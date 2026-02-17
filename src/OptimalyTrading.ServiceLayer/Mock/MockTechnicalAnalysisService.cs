using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockTechnicalAnalysisService : ITechnicalAnalysisService
{
    public Task<TechnicalIndicators?> GetIndicatorsAsync(int instrumentId, Timeframe timeframe, CancellationToken ct = default)
    {
        return Task.FromResult<TechnicalIndicators?>(null);
    }

    public Task<Dictionary<Timeframe, TechnicalIndicators>> GetMTFAnalysisAsync(int instrumentId, CancellationToken ct = default)
    {
        return Task.FromResult(new Dictionary<Timeframe, TechnicalIndicators>());
    }
}
