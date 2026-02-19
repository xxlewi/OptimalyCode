using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockTechnicalAnalysisService : ITechnicalAnalysisService
{
    private static readonly Dictionary<int, Dictionary<Timeframe, TechnicalIndicators>> _mockData = new()
    {
        [1] = new Dictionary<Timeframe, TechnicalIndicators>
        {
            [Timeframe.D1] = new TechnicalIndicators
            {
                Id = 1,
                InstrumentId = 1,
                Timestamp = DateTime.UtcNow,
                Timeframe = Timeframe.D1,
                RSI = 62.3m,
                MACD = 2.45m,
                MACDSignal = 1.80m,
                MACDHistogram = 0.65m,
                SMA20 = 872.30m,
                SMA50 = 845.60m,
                SMA200 = 780.40m,
                EMA12 = 880.50m,
                EMA26 = 865.20m,
                BBUpper = 920.00m,
                BBMiddle = 885.00m,
                BBLower = 850.00m,
                ATR = 28.50m,
                ADX = 38.2m
            },
            [Timeframe.H4] = new TechnicalIndicators
            {
                Id = 2,
                InstrumentId = 1,
                Timestamp = DateTime.UtcNow,
                Timeframe = Timeframe.H4,
                RSI = 58.1m,
                MACD = 1.82m,
                MACDSignal = 1.20m,
                MACDHistogram = 0.62m,
                SMA20 = 885.10m,
                SMA50 = 860.20m,
                SMA200 = 810.50m,
                EMA12 = 888.00m,
                EMA26 = 870.50m,
                BBUpper = 905.00m,
                BBMiddle = 887.50m,
                BBLower = 870.00m,
                ATR = 15.20m,
                ADX = 28.5m
            },
            [Timeframe.H1] = new TechnicalIndicators
            {
                Id = 3,
                InstrumentId = 1,
                Timestamp = DateTime.UtcNow,
                Timeframe = Timeframe.H1,
                RSI = 55.2m,
                MACD = 1.25m,
                MACDSignal = 0.90m,
                MACDHistogram = 0.35m,
                SMA20 = 888.50m,
                SMA50 = 875.30m,
                SMA200 = 830.10m,
                EMA12 = 890.20m,
                EMA26 = 878.80m,
                BBUpper = 895.00m,
                BBMiddle = 889.00m,
                BBLower = 883.00m,
                ATR = 8.40m,
                ADX = 22.1m
            }
        }
    };

    public Task<TechnicalIndicators?> GetIndicatorsAsync(int instrumentId, Timeframe timeframe, CancellationToken ct = default)
    {
        if (_mockData.TryGetValue(instrumentId, out var timeframeData) &&
            timeframeData.TryGetValue(timeframe, out var indicators))
        {
            return Task.FromResult<TechnicalIndicators?>(indicators);
        }

        return Task.FromResult<TechnicalIndicators?>(new TechnicalIndicators
        {
            InstrumentId = instrumentId,
            Timestamp = DateTime.UtcNow,
            Timeframe = timeframe,
            RSI = 50.0m,
            MACD = 0.0m,
            MACDSignal = 0.0m,
            MACDHistogram = 0.0m,
            SMA20 = 100.0m,
            SMA50 = 100.0m,
            SMA200 = 100.0m,
            EMA12 = 100.0m,
            EMA26 = 100.0m,
            BBUpper = 105.0m,
            BBMiddle = 100.0m,
            BBLower = 95.0m,
            ATR = 2.0m,
            ADX = 20.0m
        });
    }

    public Task<Dictionary<Timeframe, TechnicalIndicators>> GetMTFAnalysisAsync(int instrumentId, CancellationToken ct = default)
    {
        if (_mockData.TryGetValue(instrumentId, out var timeframeData))
        {
            return Task.FromResult(timeframeData);
        }

        return Task.FromResult(new Dictionary<Timeframe, TechnicalIndicators>
        {
            [Timeframe.D1] = new TechnicalIndicators
            {
                InstrumentId = instrumentId,
                Timestamp = DateTime.UtcNow,
                Timeframe = Timeframe.D1,
                RSI = 50.0m,
                MACD = 0.0m,
                ATR = 2.0m,
                ADX = 20.0m
            },
            [Timeframe.H4] = new TechnicalIndicators
            {
                InstrumentId = instrumentId,
                Timestamp = DateTime.UtcNow,
                Timeframe = Timeframe.H4,
                RSI = 50.0m,
                MACD = 0.0m,
                ATR = 1.5m,
                ADX = 18.0m
            },
            [Timeframe.H1] = new TechnicalIndicators
            {
                InstrumentId = instrumentId,
                Timestamp = DateTime.UtcNow,
                Timeframe = Timeframe.H1,
                RSI = 50.0m,
                MACD = 0.0m,
                ATR = 1.0m,
                ADX = 15.0m
            }
        });
    }
}
