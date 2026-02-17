using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface ITechnicalAnalysisService
{
    Task<TechnicalIndicators?> GetIndicatorsAsync(int instrumentId, Timeframe timeframe, CancellationToken ct = default);

    Task<Dictionary<Timeframe, TechnicalIndicators>> GetMTFAnalysisAsync(int instrumentId, CancellationToken ct = default);
}
