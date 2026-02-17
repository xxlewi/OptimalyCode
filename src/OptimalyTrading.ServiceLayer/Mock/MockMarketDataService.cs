using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockMarketDataService : IMarketDataService
{
    public Task<List<Instrument>> GetInstrumentsAsync(MarketType? marketType = null, CancellationToken ct = default)
    {
        return Task.FromResult(new List<Instrument>());
    }

    public Task<List<Candle>> GetCandlesAsync(int instrumentId, Timeframe timeframe, int count = 100, CancellationToken ct = default)
    {
        return Task.FromResult(new List<Candle>());
    }

    public Task<decimal> GetLivePriceAsync(int instrumentId, CancellationToken ct = default)
    {
        return Task.FromResult(0m);
    }
}
