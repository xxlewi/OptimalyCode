using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockFundamentalService : IFundamentalService
{
    private readonly Dictionary<int, string> _instrumentIdToTicker = new()
    {
        { 1, "NVDA" },
        { 2, "AAPL" },
        { 3, "MSFT" },
        { 4, "META" },
        { 5, "TSLA" },
        { 10, "EUR/USD" },
        { 11, "GBP/USD" },
        { 12, "USD/JPY" }
    };

    private readonly Dictionary<string, FundamentalData> _fundamentalsData = new()
    {
        {
            "NVDA", new FundamentalData
            {
                Id = 1,
                InstrumentId = 1,
                PE = 45.2m,
                PEG = 1.8m,
                DebtToEquity = 0.41m,
                Revenue = 122.0m,
                FreeCashFlow = 28.5m,
                EPS = 168.0m,
                UpdatedAt = DateTime.UtcNow.AddHours(-2)
            }
        },
        {
            "AAPL", new FundamentalData
            {
                Id = 2,
                InstrumentId = 2,
                PE = 32.5m,
                PEG = 2.4m,
                DebtToEquity = 1.85m,
                Revenue = 12.0m,
                FreeCashFlow = 110.5m,
                EPS = 8.5m,
                UpdatedAt = DateTime.UtcNow.AddHours(-2)
            }
        },
        {
            "MSFT", new FundamentalData
            {
                Id = 3,
                InstrumentId = 3,
                PE = 38.8m,
                PEG = 2.2m,
                DebtToEquity = 0.52m,
                Revenue = 18.0m,
                FreeCashFlow = 72.3m,
                EPS = 15.2m,
                UpdatedAt = DateTime.UtcNow.AddHours(-3)
            }
        },
        {
            "META", new FundamentalData
            {
                Id = 4,
                InstrumentId = 4,
                PE = 28.4m,
                PEG = 1.5m,
                DebtToEquity = 0.18m,
                Revenue = 35.0m,
                FreeCashFlow = 45.8m,
                EPS = 42.0m,
                UpdatedAt = DateTime.UtcNow.AddHours(-1)
            }
        },
        {
            "TSLA", new FundamentalData
            {
                Id = 5,
                InstrumentId = 5,
                PE = 78.5m,
                PEG = 3.8m,
                DebtToEquity = 0.32m,
                Revenue = 25.0m,
                FreeCashFlow = 8.2m,
                EPS = 28.0m,
                UpdatedAt = DateTime.UtcNow.AddHours(-4)
            }
        }
    };

    public Task<FundamentalData?> GetFundamentalsAsync(int instrumentId, CancellationToken ct = default)
    {
        if (!_instrumentIdToTicker.TryGetValue(instrumentId, out var ticker))
        {
            return Task.FromResult<FundamentalData?>(null);
        }

        if (ticker.Contains("/"))
        {
            return Task.FromResult<FundamentalData?>(null);
        }

        if (_fundamentalsData.TryGetValue(ticker, out var fundamentals))
        {
            return Task.FromResult<FundamentalData?>(fundamentals);
        }

        return Task.FromResult<FundamentalData?>(null);
    }

    public Task<List<FundamentalData>> GetEarningsHistoryAsync(int instrumentId, int quarters = 4, CancellationToken ct = default)
    {
        if (!_instrumentIdToTicker.TryGetValue(instrumentId, out var ticker))
        {
            return Task.FromResult(new List<FundamentalData>());
        }

        if (ticker.Contains("/"))
        {
            return Task.FromResult(new List<FundamentalData>());
        }

        var baseEps = ticker switch
        {
            "NVDA" => 4.0m,
            "AAPL" => 1.5m,
            "MSFT" => 2.2m,
            "META" => 3.8m,
            "TSLA" => 0.8m,
            _ => 1.0m
        };

        var history = new List<FundamentalData>();
        var quarterNames = new[] { "Q1", "Q2", "Q3", "Q4" };
        var currentYear = DateTime.UtcNow.Year;

        for (int i = 0; i < quarters && i < 4; i++)
        {
            var quarterIndex = 3 - i;
            var year = quarterIndex < 0 ? currentYear - 1 : currentYear;
            var actualQuarterIndex = quarterIndex < 0 ? 4 + quarterIndex : quarterIndex;

            var growthFactor = 1.0m + (0.15m * (quarters - i));
            var eps = baseEps * growthFactor;

            history.Add(new FundamentalData
            {
                Id = i + 1,
                InstrumentId = instrumentId,
                PE = 0,
                PEG = 0,
                DebtToEquity = 0,
                Revenue = eps * 20,
                FreeCashFlow = eps * 5,
                EPS = eps,
                UpdatedAt = new DateTime(year, (actualQuarterIndex * 3) + 1, 1, 0, 0, 0, DateTimeKind.Utc)
            });
        }

        return Task.FromResult(history);
    }

    public Task<List<InsiderTrade>> GetInsiderTradesAsync(int instrumentId, int count = 10, CancellationToken ct = default)
    {
        if (!_instrumentIdToTicker.TryGetValue(instrumentId, out var ticker))
        {
            return Task.FromResult(new List<InsiderTrade>());
        }

        if (ticker.Contains("/"))
        {
            return Task.FromResult(new List<InsiderTrade>());
        }

        var trades = new List<InsiderTrade>();
        var names = ticker switch
        {
            "NVDA" => new[] { "Jensen Huang", "Colette Kress", "Ajay Puri" },
            "AAPL" => new[] { "Tim Cook", "Luca Maestri", "Jeff Williams" },
            "MSFT" => new[] { "Satya Nadella", "Amy Hood", "Brad Smith" },
            "META" => new[] { "Mark Zuckerberg", "Sheryl Sandberg", "David Wehner" },
            "TSLA" => new[] { "Elon Musk", "Zachary Kirkhorn", "Andrew Baglino" },
            _ => new[] { "Insider A", "Insider B", "Insider C" }
        };

        var random = new Random(ticker.GetHashCode());
        var basePrice = ticker switch
        {
            "NVDA" => 880m,
            "AAPL" => 185m,
            "MSFT" => 420m,
            "META" => 520m,
            "TSLA" => 245m,
            _ => 100m
        };

        for (int i = 0; i < Math.Min(count, 10); i++)
        {
            var daysAgo = i * 7 + random.Next(0, 7);
            var tradeType = random.Next(0, 10) > 6 ? "BUY" : "SELL";
            var shares = (random.Next(10, 200) * 1000);
            var priceVariation = 1.0m + ((decimal)random.Next(-10, 10) / 100m);

            trades.Add(new InsiderTrade
            {
                Id = i + 1,
                InstrumentId = instrumentId,
                Date = DateTime.UtcNow.AddDays(-daysAgo),
                Name = names[i % names.Length],
                TradeType = tradeType,
                Shares = shares,
                Price = basePrice * priceVariation,
                CreatedAt = DateTime.UtcNow.AddDays(-daysAgo)
            });
        }

        return Task.FromResult(trades);
    }
}
