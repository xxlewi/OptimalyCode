using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockSignalService : ISignalService
{
    private static readonly List<Signal> _signals = new()
    {
        new Signal
        {
            Id = 1,
            InstrumentId = 1,
            Direction = SignalDirection.Long,
            Confidence = 78m,
            StopLoss = 865m,
            TakeProfit = 940m,
            GeneratedAt = DateTime.Today.AddHours(9),
            Modules = "Technical,Fundamental,Sentiment,ML",
            Notes = "Entry=890.00|Technical=LONG (ADX 38, RSI 62)|Fundamental=SILNÝ (EPS +168%, D/E ok)|Sentiment=+0.7 (velmi pozitivní)|ML=LONG (74% confidence)",
            Instrument = new Instrument { Id = 1, Ticker = "NVDA", Name = "NVIDIA Corporation", MarketType = MarketType.Stock, Exchange = "NASDAQ" }
        },
        new Signal
        {
            Id = 2,
            InstrumentId = 2,
            Direction = SignalDirection.Short,
            Confidence = 65m,
            StopLoss = 1.0920m,
            TakeProfit = 1.0810m,
            GeneratedAt = DateTime.Today.AddHours(8),
            Modules = "Technical,Sentiment",
            Notes = "Entry=1.0865|Technical=SHORT (SMA bearish cross)|Fundamental=N/A (forex)|Sentiment=-0.3 (slabý sentiment)",
            Instrument = new Instrument { Id = 2, Ticker = "EUR/USD", Name = "Euro / US Dollar", MarketType = MarketType.Forex, Exchange = "FX" }
        },
        new Signal
        {
            Id = 3,
            InstrumentId = 3,
            Direction = SignalDirection.Short,
            Confidence = 61m,
            StopLoss = 1.2700m,
            TakeProfit = 1.2560m,
            GeneratedAt = DateTime.Today.AddHours(8).AddMinutes(30),
            Modules = "ForexTrend",
            Instrument = new Instrument { Id = 3, Ticker = "GBP/USD", Name = "British Pound / US Dollar", MarketType = MarketType.Forex, Exchange = "FX" }
        },
        new Signal
        {
            Id = 4,
            InstrumentId = 4,
            Direction = SignalDirection.Long,
            Confidence = 68m,
            StopLoss = 180m,
            TakeProfit = 195m,
            GeneratedAt = DateTime.Today.AddHours(9).AddMinutes(15),
            Modules = "FallenAngel,EarningsFilter",
            Instrument = new Instrument { Id = 4, Ticker = "AAPL", Name = "Apple Inc.", MarketType = MarketType.Stock, Exchange = "NASDAQ" }
        },
        new Signal
        {
            Id = 5,
            InstrumentId = 5,
            Direction = SignalDirection.Short,
            Confidence = 55m,
            StopLoss = 84m,
            TakeProfit = 79m,
            GeneratedAt = DateTime.Today.AddHours(10),
            Modules = "SectorRotation",
            Instrument = new Instrument { Id = 5, Ticker = "XLE", Name = "Energy Select Sector SPDR Fund", MarketType = MarketType.ETF, Exchange = "NYSE" }
        }
    };

    public Task<List<Signal>> GetSignalsAsync(int? instrumentId = null, CancellationToken ct = default)
    {
        var signals = _signals.AsEnumerable();

        if (instrumentId.HasValue)
        {
            signals = signals.Where(s => s.InstrumentId == instrumentId.Value);
        }

        var result = signals
            .OrderByDescending(s => s.Confidence)
            .ToList();

        return Task.FromResult(result);
    }

    public Task<Signal?> GetSignalAsync(int instrumentId, CancellationToken ct = default)
    {
        var signal = _signals.FirstOrDefault(s => s.InstrumentId == instrumentId);
        return Task.FromResult(signal);
    }

    public Task<List<Signal>> GetHistoryAsync(int instrumentId, int count = 50, CancellationToken ct = default)
    {
        return Task.FromResult(new List<Signal>());
    }

    public Task<SignalStats> GetStatsAsync(CancellationToken ct = default)
    {
        return Task.FromResult(new SignalStats(0, 0, 0m));
    }
}
