using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;
using OptimalyTrading.DTO;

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

    private static readonly List<SignalHistoryRecord> _allSignals = new()
    {
        // 15.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 15), ScreenName = "Fallen Angel", Ticker = "NFLX", Direction = "Long", Confidence = 82, EntryPrice = 425m, CurrentPrice = 425m, ReturnPercent = null, Status = "NOVÍ" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 15), ScreenName = "Forex Trend", Ticker = "EUR/USD", Direction = "Long", Confidence = 72, EntryPrice = 1.0850m, CurrentPrice = 1.0862m, ReturnPercent = 0.11m, Status = "OTEVRENO" },
        
        // 14.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 14), ScreenName = "Fallen Angel", Ticker = "DIS", Direction = "Long", Confidence = 75, EntryPrice = 85m, CurrentPrice = 92m, ReturnPercent = 8.24m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 14), ScreenName = "Forex Trend", Ticker = "GBP/USD", Direction = "Short", Confidence = 68, EntryPrice = 1.2750m, CurrentPrice = 1.2735m, ReturnPercent = -0.12m, Status = "OTEVRENO" },
        
        // 13.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 13), ScreenName = "Sector Rotation", Ticker = "XLP", Direction = "Long", Confidence = 71, EntryPrice = 45m, CurrentPrice = 46.2m, ReturnPercent = 2.67m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 13), ScreenName = "Fallen Angel", Ticker = "AMD", Direction = "Short", Confidence = 69, EntryPrice = 148m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 12.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 12), ScreenName = "Forex Trend", Ticker = "USD/JPY", Direction = "Long", Confidence = 74, EntryPrice = 148.50m, CurrentPrice = 148.72m, ReturnPercent = 0.15m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 12), ScreenName = "Fallen Angel", Ticker = "NVDA", Direction = "Long", Confidence = 85, EntryPrice = 890m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        
        // 11.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 11), ScreenName = "Sector Rotation", Ticker = "XLY", Direction = "Short", Confidence = 67, EntryPrice = 132m, CurrentPrice = 130.5m, ReturnPercent = -1.14m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 11), ScreenName = "Forex Trend", Ticker = "EUR/USD", Direction = "Short", Confidence = 70, EntryPrice = 1.0820m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 10.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 10), ScreenName = "Fallen Angel", Ticker = "DIS", Direction = "Long", Confidence = 75, EntryPrice = 85m, CurrentPrice = 92m, ReturnPercent = 8.24m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 10), ScreenName = "Sector Rotation", Ticker = "XLE", Direction = "Short", Confidence = 63, EntryPrice = 78m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 09.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 9), ScreenName = "Forex Trend", Ticker = "GBP/USD", Direction = "Long", Confidence = 73, EntryPrice = 1.2680m, CurrentPrice = 1.2735m, ReturnPercent = 0.43m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 9), ScreenName = "Fallen Angel", Ticker = "AMZN", Direction = "Long", Confidence = 78, EntryPrice = 165m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        
        // 08.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 8), ScreenName = "Sector Rotation", Ticker = "XLK", Direction = "Long", Confidence = 76, EntryPrice = 135m, CurrentPrice = 138.5m, ReturnPercent = 2.59m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 8), ScreenName = "Forex Trend", Ticker = "USD/JPY", Direction = "Short", Confidence = 69, EntryPrice = 148.20m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 07.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 7), ScreenName = "Fallen Angel", Ticker = "TSLA", Direction = "Short", Confidence = 71, EntryPrice = 215m, CurrentPrice = 208m, ReturnPercent = -3.26m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 7), ScreenName = "Sector Rotation", Ticker = "XLI", Direction = "Long", Confidence = 72, EntryPrice = 108m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        
        // 06.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 6), ScreenName = "Forex Trend", Ticker = "EUR/USD", Direction = "Long", Confidence = 74, EntryPrice = 1.0850m, CurrentPrice = 1.0920m, ReturnPercent = 0.65m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 6), ScreenName = "Fallen Angel", Ticker = "META", Direction = "Long", Confidence = 80, EntryPrice = 375m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        
        // 05.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 5), ScreenName = "Sector Rotation", Ticker = "XHB", Direction = "Short", Confidence = 64, EntryPrice = 185m, CurrentPrice = 192m, ReturnPercent = 3.78m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 5), ScreenName = "Forex Trend", Ticker = "GBP/USD", Direction = "Short", Confidence = 68, EntryPrice = 1.2750m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 04.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 4), ScreenName = "Fallen Angel", Ticker = "NFLX", Direction = "Long", Confidence = 82, EntryPrice = 425m, CurrentPrice = 438m, ReturnPercent = 3.06m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 4), ScreenName = "Sector Rotation", Ticker = "XOP", Direction = "Short", Confidence = 66, EntryPrice = 145m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        
        // 03.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 3), ScreenName = "Forex Trend", Ticker = "USD/JPY", Direction = "Long", Confidence = 75, EntryPrice = 148.30m, CurrentPrice = 149.10m, ReturnPercent = 0.54m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 3), ScreenName = "Fallen Angel", Ticker = "NVDA", Direction = "Long", Confidence = 85, EntryPrice = 890m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        
        // 02.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 2), ScreenName = "Sector Rotation", Ticker = "XLU", Direction = "Long", Confidence = 70, EntryPrice = 82m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 2), ScreenName = "Forex Trend", Ticker = "EUR/USD", Direction = "Short", Confidence = 67, EntryPrice = 1.0820m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 01.02.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 1), ScreenName = "Fallen Angel", Ticker = "AMZN", Direction = "Long", Confidence = 78, EntryPrice = 165m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        new SignalHistoryRecord { Date = new DateTime(2026, 2, 1), ScreenName = "Sector Rotation", Ticker = "XLV", Direction = "Long", Confidence = 73, EntryPrice = 145m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        
        // 31.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 31), ScreenName = "Forex Trend", Ticker = "GBP/USD", Direction = "Long", Confidence = 73, EntryPrice = 1.2680m, CurrentPrice = 1.2735m, ReturnPercent = 0.43m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 31), ScreenName = "Fallen Angel", Ticker = "TSLA", Direction = "Short", Confidence = 71, EntryPrice = 215m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 30.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 30), ScreenName = "Sector Rotation", Ticker = "XLE", Direction = "Short", Confidence = 63, EntryPrice = 78m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 30), ScreenName = "Forex Trend", Ticker = "USD/JPY", Direction = "Long", Confidence = 75, EntryPrice = 148.30m, CurrentPrice = 149.10m, ReturnPercent = 0.54m, Status = "OTEVRENO" },
        
        // 29.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 29), ScreenName = "Fallen Angel", Ticker = "META", Direction = "Long", Confidence = 80, EntryPrice = 375m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 29), ScreenName = "Sector Rotation", Ticker = "XLK", Direction = "Long", Confidence = 76, EntryPrice = 135m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        
        // 28.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 28), ScreenName = "Forex Trend", Ticker = "EUR/USD", Direction = "Long", Confidence = 74, EntryPrice = 1.0850m, CurrentPrice = 1.0920m, ReturnPercent = 0.65m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 28), ScreenName = "Fallen Angel", Ticker = "AAPL", Direction = "Long", Confidence = 68, EntryPrice = 185m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 27.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 27), ScreenName = "Sector Rotation", Ticker = "XLP", Direction = "Long", Confidence = 71, EntryPrice = 45m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 27), ScreenName = "Forex Trend", Ticker = "GBP/USD", Direction = "Short", Confidence = 68, EntryPrice = 1.2750m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 26.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 26), ScreenName = "Fallen Angel", Ticker = "NVDA", Direction = "Long", Confidence = 85, EntryPrice = 890m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 26), ScreenName = "Sector Rotation", Ticker = "XLY", Direction = "Short", Confidence = 67, EntryPrice = 132m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 25.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 25), ScreenName = "Forex Trend", Ticker = "USD/JPY", Direction = "Long", Confidence = 74, EntryPrice = 148.50m, CurrentPrice = 149.20m, ReturnPercent = 0.47m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 25), ScreenName = "Fallen Angel", Ticker = "AMD", Direction = "Short", Confidence = 69, EntryPrice = 148m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 24.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 24), ScreenName = "Sector Rotation", Ticker = "XHB", Direction = "Short", Confidence = 64, EntryPrice = 185m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 24), ScreenName = "Forex Trend", Ticker = "EUR/USD", Direction = "Short", Confidence = 67, EntryPrice = 1.0820m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 23.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 23), ScreenName = "Fallen Angel", Ticker = "AMZN", Direction = "Long", Confidence = 78, EntryPrice = 165m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 23), ScreenName = "Sector Rotation", Ticker = "XLI", Direction = "Long", Confidence = 72, EntryPrice = 108m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        
        // 22.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 22), ScreenName = "Forex Trend", Ticker = "GBP/USD", Direction = "Long", Confidence = 73, EntryPrice = 1.2680m, CurrentPrice = 1.2735m, ReturnPercent = 0.43m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 22), ScreenName = "Fallen Angel", Ticker = "TSLA", Direction = "Short", Confidence = 71, EntryPrice = 215m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 21.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 21), ScreenName = "Sector Rotation", Ticker = "XLE", Direction = "Short", Confidence = 63, EntryPrice = 78m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 21), ScreenName = "Forex Trend", Ticker = "EUR/USD", Direction = "Short", Confidence = 67, EntryPrice = 1.0820m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 20.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 20), ScreenName = "Fallen Angel", Ticker = "NVDA", Direction = "Long", Confidence = 85, EntryPrice = 890m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 20), ScreenName = "Sector Rotation", Ticker = "XLK", Direction = "Long", Confidence = 76, EntryPrice = 135m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        
        // 19.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 19), ScreenName = "Forex Trend", Ticker = "USD/JPY", Direction = "Long", Confidence = 75, EntryPrice = 148.30m, CurrentPrice = 149.10m, ReturnPercent = 0.54m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 19), ScreenName = "Fallen Angel", Ticker = "AAPL", Direction = "Long", Confidence = 68, EntryPrice = 185m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 18.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 18), ScreenName = "Sector Rotation", Ticker = "XLP", Direction = "Long", Confidence = 71, EntryPrice = 45m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 18), ScreenName = "Forex Trend", Ticker = "GBP/USD", Direction = "Short", Confidence = 68, EntryPrice = 1.2750m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 17.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 17), ScreenName = "Fallen Angel", Ticker = "AMD", Direction = "Short", Confidence = 69, EntryPrice = 148m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 17), ScreenName = "Sector Rotation", Ticker = "XLY", Direction = "Short", Confidence = 67, EntryPrice = 132m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        
        // 16.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 16), ScreenName = "Forex Trend", Ticker = "EUR/USD", Direction = "Long", Confidence = 74, EntryPrice = 1.0850m, CurrentPrice = 1.0920m, ReturnPercent = 0.65m, Status = "OTEVRENO" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 16), ScreenName = "Fallen Angel", Ticker = "AMZN", Direction = "Long", Confidence = 78, EntryPrice = 165m, CurrentPrice = null, ReturnPercent = null, Status = "NOVÍ" },
        
        // 15.01.2026
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 15), ScreenName = "Sector Rotation", Ticker = "XHB", Direction = "Short", Confidence = 64, EntryPrice = 185m, CurrentPrice = null, ReturnPercent = null, Status = "NEUSPECH" },
        new SignalHistoryRecord { Date = new DateTime(2026, 1, 15), ScreenName = "Forex Trend", Ticker = "GBP/USD", Direction = "Long", Confidence = 73, EntryPrice = 1.2680m, CurrentPrice = 1.2735m, ReturnPercent = 0.43m, Status = "OTEVRENO" }
    };

    public Task<List<Signal>> GetSignalsAsync(int? instrumentId = null, CancellationToken ct = default)
    {
        var result = _signals;
        if (instrumentId.HasValue)
        {
            result = result.Where(s => s.InstrumentId == instrumentId.Value).ToList();
        }
        return Task.FromResult(result);
    }

    public Task<Signal?> GetSignalAsync(int instrumentId, CancellationToken ct = default)
    {
        return Task.FromResult(_signals.FirstOrDefault(s => s.InstrumentId == instrumentId));
    }

    public Task<List<Signal>> GetHistoryAsync(int instrumentId, int count = 50, CancellationToken ct = default)
    {
        var result = _signals.Where(s => s.InstrumentId == instrumentId).Take(count).ToList();
        return Task.FromResult(result);
    }

    public Task<SignalStats> GetStatsAsync(CancellationToken ct = default)
    {
        var stats = new SignalStats(
            TotalSignals: _signals.Count,
            ActiveSignals: _signals.Count(s => s.StopLoss != null && s.TakeProfit != null),
            WinRate: 72
        );
        return Task.FromResult(stats);
    }

    public Task<SignalStatistics> GetStatisticsAsync(CancellationToken ct = default)
    {
        var totalSignals = _allSignals.Count;
        var signalsThisMonth = _allSignals.Count(s => s.Date.Month == DateTime.Now.Month && s.Date.Year == DateTime.Now.Year);
        var successfulSignals = _allSignals.Count(s => s.Status == "USPECH");
        var hitRate = totalSignals > 0 ? Math.Round((double)successfulSignals / totalSignals * 100, 1) : 0;
        var hitRateChange = 3.2;
        
        var avgReturn = _allSignals.Where(s => s.ReturnPercent.HasValue).Average(s => (double)s.ReturnPercent.Value);
        var avgReturnChange = 1.5;
        
        var sharpeRatio = 1.23;
        var sharpeRatioTrend = "▲ stabilní";
        
        var stats = new SignalStatistics
        {
            TotalSignals = totalSignals,
            SignalsThisMonth = signalsThisMonth,
            HitRate = hitRate,
            HitRateChange = hitRateChange,
            AvgReturn = avgReturn,
            AvgReturnChange = avgReturnChange,
            SharpeRatio = sharpeRatio,
            SharpeRatioTrend = sharpeRatioTrend
        };
        
        return Task.FromResult(stats);
    }

    public Task<PerformanceData> GetPerformanceDataAsync(CancellationToken ct = default)
    {
        var months = new List<string>
        {
            "Led", "Úno", "Bře", "Dub", "Kvě", "Čer",
            "Čvc", "Srp", "Zář", "Říj", "Lis", "Pro"
        };
        
        var totalReturns = new List<decimal>
        {
            1.2m, 2.8m, -0.5m, 3.4m, 1.9m, 2.1m,
            -0.8m, 4.3m, 2.7m, 1.5m, 3.8m, 2.4m
        };
        
        var screenReturns = new Dictionary<string, List<decimal>>
        {
            { "Fallen Angel", new List<decimal> { 0.8m, 2.1m, -0.3m, 2.5m, 1.4m, 1.6m, -0.6m, 3.2m, 2.1m, 1.1m, 2.9m, 1.8m } },
            { "Forex Trend", new List<decimal> { 0.3m, 0.5m, -0.1m, 0.7m, 0.4m, 0.3m, -0.2m, 0.9m, 0.5m, 0.3m, 0.7m, 0.4m } },
            { "Sector Rotation", new List<decimal> { 0.1m, 0.2m, -0.1m, 0.2m, 0.1m, 0.2m, -0.1m, 0.3m, 0.2m, 0.1m, 0.2m, 0.2m } }
        };
        
        var performance = new PerformanceData
        {
            Months = months,
            TotalReturns = totalReturns,
            ScreenReturns = screenReturns
        };
        
        return Task.FromResult(performance);
    }

    public async Task<(List<SignalHistoryRecord> Signals, int TotalCount)> GetHistoryAsync(
        string? screenName = null,
        DateTime? dateFrom = null,
        DateTime? dateTo = null,
        string? direction = null,
        string? status = null,
        int page = 1,
        int pageSize = 10,
        string? sortColumn = null,
        string? sortDirection = null,
        CancellationToken ct = default)
    {
        var query = _allSignals.AsQueryable();
        
        if (!string.IsNullOrEmpty(screenName))
        {
            query = query.Where(s => s.ScreenName == screenName);
        }
        
        if (dateFrom.HasValue)
        {
            query = query.Where(s => s.Date >= dateFrom.Value.Date);
        }
        
        if (dateTo.HasValue)
        {
            query = query.Where(s => s.Date <= dateTo.Value.Date);
        }
        
        if (!string.IsNullOrEmpty(direction))
        {
            query = query.Where(s => s.Direction == direction);
        }
        
        if (!string.IsNullOrEmpty(status))
        {
            query = query.Where(s => s.Status == status);
        }
        
        var totalCount = await Task.FromResult(query.Count());
        
        if (!string.IsNullOrEmpty(sortColumn))
        {
            query = ApplySorting(query, sortColumn!, sortDirection ?? "asc");
        }
        
        var result = await Task.FromResult(query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList());
        
        return (result, totalCount);
    }

    private static IQueryable<SignalHistoryRecord> ApplySorting(IQueryable<SignalHistoryRecord> query, string sortColumn, string sortDirection)
    {
        switch (sortColumn.ToLowerInvariant())
        {
            case "date":
                return sortDirection == "desc" 
                    ? query.OrderByDescending(s => s.Date) 
                    : query.OrderBy(s => s.Date);
            case "screenname":
                return sortDirection == "desc" 
                    ? query.OrderByDescending(s => s.ScreenName) 
                    : query.OrderBy(s => s.ScreenName);
            case "ticker":
                return sortDirection == "desc" 
                    ? query.OrderByDescending(s => s.Ticker) 
                    : query.OrderBy(s => s.Ticker);
            case "direction":
                return sortDirection == "desc" 
                    ? query.OrderByDescending(s => s.Direction) 
                    : query.OrderBy(s => s.Direction);
            case "confidence":
                return sortDirection == "desc" 
                    ? query.OrderByDescending(s => s.Confidence) 
                    : query.OrderBy(s => s.Confidence);
            case "entryprice":
                return sortDirection == "desc" 
                    ? query.OrderByDescending(s => s.EntryPrice) 
                    : query.OrderBy(s => s.EntryPrice);
            case "currentprice":
                return sortDirection == "desc" 
                    ? query.OrderByDescending(s => s.CurrentPrice) 
                    : query.OrderBy(s => s.CurrentPrice);
            case "returnpercent":
                return sortDirection == "desc" 
                    ? query.OrderByDescending(s => s.ReturnPercent) 
                    : query.OrderBy(s => s.ReturnPercent);
            case "status":
                return sortDirection == "desc" 
                    ? query.OrderByDescending(s => s.Status) 
                    : query.OrderBy(s => s.Status);
            default:
                return query;
        }
    }
}
