using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface IMarketDataService
{
    Task<List<Instrument>> GetInstrumentsAsync(MarketType? marketType = null, CancellationToken ct = default);

    Task<List<Candle>> GetCandlesAsync(int instrumentId, Timeframe timeframe, int count = 100, CancellationToken ct = default);

    Task<decimal> GetLivePriceAsync(int instrumentId, CancellationToken ct = default);
}
