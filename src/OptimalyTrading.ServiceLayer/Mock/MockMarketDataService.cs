using OptimalyTrading.Domain.DTOs;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockMarketDataService : IMarketDataService
{
    private static readonly List<Instrument> _instruments = new()
    {
        new Instrument { Id = 1, Ticker = "NVDA", Name = "NVIDIA Corporation", MarketType = MarketType.Stock, Exchange = "NASDAQ" },
        new Instrument { Id = 2, Ticker = "EUR/USD", Name = "Euro / US Dollar", MarketType = MarketType.Forex, Exchange = "FX" },
        new Instrument { Id = 3, Ticker = "AAPL", Name = "Apple Inc.", MarketType = MarketType.Stock, Exchange = "NASDAQ" },
        new Instrument { Id = 4, Ticker = "MSFT", Name = "Microsoft Corporation", MarketType = MarketType.Stock, Exchange = "NASDAQ" },
        new Instrument { Id = 5, Ticker = "META", Name = "Meta Platforms Inc.", MarketType = MarketType.Stock, Exchange = "NASDAQ" }
    };

    public Task<List<Instrument>> GetInstrumentsAsync(MarketType? marketType = null, CancellationToken ct = default)
    {
        var instruments = _instruments.AsEnumerable();

        if (marketType.HasValue)
        {
            instruments = instruments.Where(i => i.MarketType == marketType.Value);
        }

        return Task.FromResult(instruments.ToList());
    }

    public Task<List<Candle>> GetCandlesAsync(int instrumentId, Timeframe timeframe, int count = 100, CancellationToken ct = default)
    {
        var candles = GenerateRealisticCandles(instrumentId, timeframe, count);
        return Task.FromResult(candles);
    }

    private List<Candle> GenerateRealisticCandles(int instrumentId, Timeframe timeframe, int count)
    {
        var random = new Random(instrumentId);
        var candles = new List<Candle>();
        var now = DateTime.UtcNow;

        var (basePrice, atr, trend, volatility) = GetInstrumentParameters(instrumentId);
        var timeInterval = GetTimeframeInterval(timeframe);

        var currentPrice = basePrice;

        for (var i = count - 1; i >= 0; i--)
        {
            var timestamp = now.AddMinutes(-i * timeInterval);

            var open = currentPrice;
            var trendMove = trend * atr * (decimal)random.NextDouble() * 0.3m;
            var randomMove = (decimal)(random.NextDouble() - 0.5) * atr * volatility;
            var close = open + trendMove + randomMove;

            var highOffset = atr * (decimal)random.NextDouble() * 0.5m;
            var lowOffset = atr * (decimal)random.NextDouble() * 0.5m;
            var high = Math.Max(open, close) + highOffset;
            var low = Math.Min(open, close) - lowOffset;

            var volume = GenerateVolume(timeframe, random);

            candles.Add(new Candle
            {
                Id = i,
                InstrumentId = instrumentId,
                Timestamp = timestamp,
                Timeframe = timeframe,
                Open = Math.Round(open, GetPricePrecision(instrumentId)),
                High = Math.Round(high, GetPricePrecision(instrumentId)),
                Low = Math.Round(low, GetPricePrecision(instrumentId)),
                Close = Math.Round(close, GetPricePrecision(instrumentId)),
                Volume = volume
            });

            currentPrice = close;
        }

        return candles;
    }

    private (decimal basePrice, decimal atr, decimal trend, decimal volatility) GetInstrumentParameters(int instrumentId)
    {
        return instrumentId switch
        {
            1 => (890.50m, 28.0m, 0.02m, 1.0m),
            2 => (1.0885m, 0.0015m, 0.0m, 0.8m),
            3 => (238.40m, 3.5m, 0.005m, 0.9m),
            4 => (195.20m, 8.5m, -0.01m, 1.3m),
            5 => (520.10m, 12.0m, 0.015m, 1.1m),
            _ => (100.0m, 2.0m, 0.0m, 1.0m)
        };
    }

    private int GetTimeframeInterval(Timeframe timeframe)
    {
        return timeframe switch
        {
            Timeframe.M1 => 1,
            Timeframe.M5 => 5,
            Timeframe.M15 => 15,
            Timeframe.H1 => 60,
            Timeframe.H4 => 240,
            Timeframe.D1 => 1440,
            Timeframe.W1 => 10080,
            _ => 60
        };
    }

    private long GenerateVolume(Timeframe timeframe, Random random)
    {
        var baseVolume = timeframe switch
        {
            Timeframe.M1 => 50000,
            Timeframe.M5 => 200000,
            Timeframe.M15 => 500000,
            Timeframe.H1 => 1500000,
            Timeframe.H4 => 5000000,
            Timeframe.D1 => 15000000,
            Timeframe.W1 => 50000000,
            _ => 1000000
        };

        return (long)(baseVolume * (0.7 + random.NextDouble() * 0.6));
    }

    private int GetPricePrecision(int instrumentId)
    {
        return instrumentId switch
        {
            2 => 4,
            _ => 2
        };
    }

    public Task<decimal> GetLivePriceAsync(int instrumentId, CancellationToken ct = default)
    {
        return Task.FromResult(0m);
    }

    public Task<List<CurrencyStrengthDto>> GetCurrencyStrengthAsync(CancellationToken ct = default)
    {
        var currencyStrength = new List<CurrencyStrengthDto>
        {
            new() { CurrencyCode = "USD", ChangePercent = 0.35m, StrengthScore = 85 },
            new() { CurrencyCode = "EUR", ChangePercent = 0.18m, StrengthScore = 72 },
            new() { CurrencyCode = "CHF", ChangePercent = 0.08m, StrengthScore = 65 },
            new() { CurrencyCode = "AUD", ChangePercent = 0.05m, StrengthScore = 58 },
            new() { CurrencyCode = "NZD", ChangePercent = -0.02m, StrengthScore = 48 },
            new() { CurrencyCode = "CAD", ChangePercent = -0.12m, StrengthScore = 42 },
            new() { CurrencyCode = "GBP", ChangePercent = -0.22m, StrengthScore = 35 },
            new() { CurrencyCode = "JPY", ChangePercent = -0.38m, StrengthScore = 25 }
        };

        return Task.FromResult(currencyStrength);
    }

    public Task<List<InstrumentPriceDto>> GetForexPairsAsync(CancellationToken ct = default)
    {
        var forexPairs = new List<InstrumentPriceDto>
        {
            new()
            {
                Ticker = "EUR/USD",
                Name = "Euro / US Dollar",
                Price = 1.0850m,
                Change = 0.0035m,
                ChangePercent = 0.32m,
                DayHigh = 1.0875m,
                DayLow = 1.0820m,
                SignalDirection = SignalDirection.Long,
                SparklineData = new List<decimal> { 1.0820m, 1.0835m, 1.0810m, 1.0840m, 1.0850m }
            },
            new()
            {
                Ticker = "GBP/USD",
                Name = "British Pound / US Dollar",
                Price = 1.2650m,
                Change = -0.0023m,
                ChangePercent = -0.18m,
                DayHigh = 1.2690m,
                DayLow = 1.2620m,
                SignalDirection = SignalDirection.Short,
                SparklineData = new List<decimal> { 1.2680m, 1.2670m, 1.2640m, 1.2665m, 1.2650m }
            },
            new()
            {
                Ticker = "USD/JPY",
                Name = "US Dollar / Japanese Yen",
                Price = 149.50m,
                Change = 0.18m,
                ChangePercent = 0.12m,
                DayHigh = 149.80m,
                DayLow = 149.10m,
                SignalDirection = SignalDirection.Neutral,
                SparklineData = new List<decimal> { 149.30m, 149.45m, 149.20m, 149.40m, 149.50m }
            },
            new()
            {
                Ticker = "USD/CHF",
                Name = "US Dollar / Swiss Franc",
                Price = 0.8820m,
                Change = 0.0007m,
                ChangePercent = 0.08m,
                DayHigh = 0.8850m,
                DayLow = 0.8800m,
                SignalDirection = SignalDirection.Neutral,
                SparklineData = new List<decimal> { 0.8810m, 0.8825m, 0.8805m, 0.8815m, 0.8820m }
            },
            new()
            {
                Ticker = "AUD/USD",
                Name = "Australian Dollar / US Dollar",
                Price = 0.6540m,
                Change = 0.0029m,
                ChangePercent = 0.45m,
                DayHigh = 0.6560m,
                DayLow = 0.6510m,
                SignalDirection = SignalDirection.Long,
                SparklineData = new List<decimal> { 0.6515m, 0.6530m, 0.6520m, 0.6535m, 0.6540m }
            },
            new()
            {
                Ticker = "USD/CAD",
                Name = "US Dollar / Canadian Dollar",
                Price = 1.3480m,
                Change = -0.0020m,
                ChangePercent = -0.15m,
                DayHigh = 1.3510m,
                DayLow = 1.3450m,
                SignalDirection = SignalDirection.Neutral,
                SparklineData = new List<decimal> { 1.3495m, 1.3485m, 1.3475m, 1.3490m, 1.3480m }
            },
            new()
            {
                Ticker = "NZD/USD",
                Name = "New Zealand Dollar / US Dollar",
                Price = 0.6120m,
                Change = 0.0017m,
                ChangePercent = 0.28m,
                DayHigh = 0.6145m,
                DayLow = 0.6100m,
                SignalDirection = SignalDirection.Long,
                SparklineData = new List<decimal> { 0.6105m, 0.6115m, 0.6110m, 0.6125m, 0.6120m }
            },
            new()
            {
                Ticker = "GBP/JPY",
                Name = "British Pound / Japanese Yen",
                Price = 189.20m,
                Change = -0.66m,
                ChangePercent = -0.35m,
                DayHigh = 189.80m,
                DayLow = 188.50m,
                SignalDirection = SignalDirection.Short,
                SparklineData = new List<decimal> { 189.60m, 189.40m, 188.80m, 189.30m, 189.20m }
            },
            new()
            {
                Ticker = "EUR/JPY",
                Name = "Euro / Japanese Yen",
                Price = 162.15m,
                Change = 0.36m,
                ChangePercent = 0.22m,
                DayHigh = 162.50m,
                DayLow = 161.80m,
                SignalDirection = SignalDirection.Neutral,
                SparklineData = new List<decimal> { 161.90m, 162.00m, 161.85m, 162.10m, 162.15m }
            },
            new()
            {
                Ticker = "EUR/GBP",
                Name = "Euro / British Pound",
                Price = 0.8575m,
                Change = 0.0009m,
                ChangePercent = 0.10m,
                DayHigh = 0.8595m,
                DayLow = 0.8555m,
                SignalDirection = SignalDirection.Neutral,
                SparklineData = new List<decimal> { 0.8560m, 0.8570m, 0.8565m, 0.8580m, 0.8575m }
            },
            new()
            {
                Ticker = "AUD/JPY",
                Name = "Australian Dollar / Japanese Yen",
                Price = 97.80m,
                Change = 0.54m,
                ChangePercent = 0.55m,
                DayHigh = 98.10m,
                DayLow = 97.20m,
                SignalDirection = SignalDirection.Long,
                SparklineData = new List<decimal> { 97.30m, 97.50m, 97.40m, 97.70m, 97.80m }
            }
        };

        return Task.FromResult(forexPairs);
    }

    public Task<List<InstrumentPriceDto>> GetIndicesAsync(CancellationToken ct = default)
    {
        var indices = new List<InstrumentPriceDto>
        {
            new()
            {
                Ticker = "SPY",
                Name = "S&P 500 ETF",
                Price = 520.30m,
                Change = 4.22m,
                ChangePercent = 0.82m,
                DayHigh = 522.15m,
                DayLow = 518.40m,
                SignalDirection = SignalDirection.Long,
                SparklineData = new List<decimal> { 515.20m, 517.80m, 514.50m, 519.10m, 520.30m }
            },
            new()
            {
                Ticker = "QQQ",
                Name = "Nasdaq-100 ETF",
                Price = 440.10m,
                Change = 5.39m,
                ChangePercent = 1.24m,
                DayHigh = 442.30m,
                DayLow = 437.50m,
                SignalDirection = SignalDirection.Long,
                SparklineData = new List<decimal> { 433.80m, 436.20m, 434.90m, 438.50m, 440.10m }
            },
            new()
            {
                Ticker = "IWM",
                Name = "Russell 2000 ETF",
                Price = 205.40m,
                Change = 0.98m,
                ChangePercent = 0.48m,
                DayHigh = 206.80m,
                DayLow = 204.20m,
                SignalDirection = SignalDirection.Neutral,
                SparklineData = new List<decimal> { 204.80m, 205.10m, 203.90m, 205.20m, 205.40m }
            },
            new()
            {
                Ticker = "DIA",
                Name = "Dow Jones ETF",
                Price = 390.80m,
                Change = 1.36m,
                ChangePercent = 0.35m,
                DayHigh = 391.50m,
                DayLow = 389.20m,
                SignalDirection = SignalDirection.Neutral,
                SparklineData = new List<decimal> { 389.60m, 390.20m, 389.40m, 390.50m, 390.80m }
            },
            new()
            {
                Ticker = "VIX",
                Name = "Volatility Index",
                Price = 14.20m,
                Change = -0.50m,
                ChangePercent = -3.40m,
                DayHigh = 15.10m,
                DayLow = 14.05m,
                SignalDirection = SignalDirection.Neutral,
                SparklineData = new List<decimal> { 15.80m, 15.20m, 14.90m, 14.60m, 14.20m }
            },
            new()
            {
                Ticker = "DXY",
                Name = "Dollar Index",
                Price = 103.20m,
                Change = -0.31m,
                ChangePercent = -0.30m,
                DayHigh = 103.60m,
                DayLow = 103.05m,
                SignalDirection = SignalDirection.Neutral,
                SparklineData = new List<decimal> { 103.80m, 103.50m, 103.30m, 103.40m, 103.20m }
            }
        };

        return Task.FromResult(indices);
    }

    public Task<List<InstrumentPriceDto>> GetTopMoversAsync(CancellationToken ct = default)
    {
        var topMovers = new List<InstrumentPriceDto>
        {
            new()
            {
                Ticker = "NVDA",
                Name = "NVIDIA Corp",
                Price = 890.50m,
                Change = 20.35m,
                ChangePercent = 2.34m,
                DayHigh = 895.20m,
                DayLow = 875.30m,
                SignalDirection = SignalDirection.Long,
                SparklineData = new List<decimal> { 860.20m, 870.50m, 868.30m, 882.40m, 890.50m }
            },
            new()
            {
                Ticker = "TSLA",
                Name = "Tesla Inc",
                Price = 195.20m,
                Change = -3.68m,
                ChangePercent = -1.85m,
                DayHigh = 199.50m,
                DayLow = 194.80m,
                SignalDirection = SignalDirection.Short,
                SparklineData = new List<decimal> { 202.30m, 200.10m, 197.50m, 198.40m, 195.20m }
            },
            new()
            {
                Ticker = "AAPL",
                Name = "Apple Inc",
                Price = 238.40m,
                Change = 1.00m,
                ChangePercent = 0.42m,
                DayHigh = 239.80m,
                DayLow = 237.20m,
                SignalDirection = SignalDirection.Neutral,
                SparklineData = new List<decimal> { 236.50m, 237.80m, 236.90m, 238.10m, 238.40m }
            },
            new()
            {
                Ticker = "META",
                Name = "Meta Platforms Inc",
                Price = 520.10m,
                Change = 5.76m,
                ChangePercent = 1.12m,
                DayHigh = 523.40m,
                DayLow = 516.80m,
                SignalDirection = SignalDirection.Long,
                SparklineData = new List<decimal> { 512.30m, 515.60m, 513.90m, 518.20m, 520.10m }
            },
            new()
            {
                Ticker = "AMZN",
                Name = "Amazon.com Inc",
                Price = 185.60m,
                Change = 1.44m,
                ChangePercent = 0.78m,
                DayHigh = 186.90m,
                DayLow = 184.20m,
                SignalDirection = SignalDirection.Long,
                SparklineData = new List<decimal> { 182.40m, 183.80m, 182.90m, 184.50m, 185.60m }
            }
        };

        return Task.FromResult(topMovers);
    }

    public Task<List<SectorDetailDto>> GetSectorsAsync(CancellationToken ct = default)
    {
        var sectors = new List<SectorDetailDto>
        {
            new() { SectorName = "Technology",       Etf = "XLK",  Change1D =  2.1m,  Change1W =  3.5m,  Change1M =  8.2m,  Change3M =  15.1m },
            new() { SectorName = "Communication",    Etf = "XLC",  Change1D =  1.8m,  Change1W =  2.8m,  Change1M =  6.5m,  Change3M =  12.3m },
            new() { SectorName = "Financials",       Etf = "XLF",  Change1D =  0.9m,  Change1W =  1.2m,  Change1M =  3.8m,  Change3M =   7.2m },
            new() { SectorName = "Healthcare",       Etf = "XLV",  Change1D =  0.5m,  Change1W =  0.8m,  Change1M =  2.1m,  Change3M =   4.5m },
            new() { SectorName = "Industrials",      Etf = "XLI",  Change1D =  0.3m,  Change1W = -0.2m,  Change1M =  1.5m,  Change3M =   3.8m },
            new() { SectorName = "Consumer Discr.",  Etf = "XLY",  Change1D =  0.2m,  Change1W =  0.1m,  Change1M =  0.8m,  Change3M =   2.2m },
            new() { SectorName = "Cons.Staples",     Etf = "XLP",  Change1D =  0.1m,  Change1W = -0.5m,  Change1M = -0.8m,  Change3M =   1.2m },
            new() { SectorName = "Utilities",        Etf = "XLU",  Change1D = -0.2m,  Change1W = -0.8m,  Change1M = -1.5m,  Change3M =  -2.1m },
            new() { SectorName = "Materials",        Etf = "XLB",  Change1D = -0.3m,  Change1W = -1.0m,  Change1M = -2.2m,  Change3M =  -3.5m },
            new() { SectorName = "Real Estate",      Etf = "XLRE", Change1D = -0.4m,  Change1W = -1.2m,  Change1M = -3.5m,  Change3M =  -5.8m },
            new() { SectorName = "Energy",           Etf = "XLE",  Change1D = -1.5m,  Change1W = -2.8m,  Change1M = -5.2m,  Change3M =  -8.1m }
        };

        return Task.FromResult(sectors);
    }
}
