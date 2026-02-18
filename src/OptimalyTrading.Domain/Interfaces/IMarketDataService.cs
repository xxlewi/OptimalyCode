using OptimalyTrading.Domain.DTOs;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface IMarketDataService
{
    Task<List<Instrument>> GetInstrumentsAsync(MarketType? marketType = null, CancellationToken ct = default);

    Task<List<Candle>> GetCandlesAsync(int instrumentId, Timeframe timeframe, int count = 100, CancellationToken ct = default);

    Task<decimal> GetLivePriceAsync(int instrumentId, CancellationToken ct = default);

    Task<List<CurrencyStrengthDto>> GetCurrencyStrengthAsync(CancellationToken ct = default);

    Task<List<InstrumentPriceDto>> GetForexPairsAsync(CancellationToken ct = default);

    Task<List<InstrumentPriceDto>> GetIndicesAsync(CancellationToken ct = default);

    Task<List<InstrumentPriceDto>> GetTopMoversAsync(CancellationToken ct = default);

    Task<List<SectorDetailDto>> GetSectorsAsync(CancellationToken ct = default);
}
