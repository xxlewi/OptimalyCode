using OptimalyTrading.Domain.DTOs;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockEconomicCalendarService : IEconomicCalendarService
{
    public Task<List<EconomicEvent>> GetUpcomingEventsAsync(int days = 7, CancellationToken ct = default)
    {
        var events = new List<EconomicEvent>
        {
            new EconomicEvent
            {
                Id = 1,
                Name = "US CPI (Consumer Prices)",
                EventDateTime = DateTime.Today.AddHours(14.5),
                Impact = "High",
                Currency = "USD",
                Forecast = "3.1%",
                Previous = "3.4%"
            },
            new EconomicEvent
            {
                Id = 2,
                Name = "US NFP (zamestnanost)",
                EventDateTime = DateTime.Today.AddDays(1).AddHours(14.5),
                Impact = "High",
                Currency = "USD",
                Forecast = "185K",
                Previous = "256K"
            },
            new EconomicEvent
            {
                Id = 3,
                Name = "AAPL Earnings Q1",
                EventDateTime = new DateTime(DateTime.Today.Year, 2, 20, 21, 0, 0),
                Impact = "Medium",
                Currency = "USD",
                Forecast = "$2.35 EPS",
                Previous = "$2.18 EPS"
            },
            new EconomicEvent
            {
                Id = 4,
                Name = "Fed Meeting (sazby)",
                EventDateTime = new DateTime(DateTime.Today.Year, 2, 27, 20, 0, 0),
                Impact = "High",
                Currency = "USD",
                Forecast = "4.25-4.50%",
                Previous = "4.25-4.50%"
            },
            new EconomicEvent
            {
                Id = 5,
                Name = "ECB Rate Decision",
                EventDateTime = new DateTime(DateTime.Today.Year, 3, 6, 13, 45, 0),
                Impact = "Medium",
                Currency = "EUR",
                Forecast = "2.65%",
                Previous = "2.90%"
            }
        };

        var result = events
            .Where(e => e.EventDateTime >= DateTime.Today && e.EventDateTime <= DateTime.Today.AddDays(days))
            .OrderBy(e => e.EventDateTime)
            .ToList();

        return Task.FromResult(result);
    }

    public Task<List<EarningsEventDto>> GetEarningsCalendar(DateTime from, DateTime to, CancellationToken ct = default)
    {
        var today = DateTime.Now;

        var events = new List<EarningsEventDto>
        {
            new EarningsEventDto
            {
                Date = new DateTime(today.Year, 2, 18),
                Ticker = "NVDA",
                CompanyName = "NVIDIA Corp",
                Timing = "AfterMarket",
                EstimatedEps = 5.40m,
                PreviousEps = 4.93m
            },
            new EarningsEventDto
            {
                Date = new DateTime(today.Year, 2, 19),
                Ticker = "WMT",
                CompanyName = "Walmart",
                Timing = "BeforeMarket",
                EstimatedEps = 1.65m,
                PreviousEps = 1.56m
            },
            new EarningsEventDto
            {
                Date = new DateTime(today.Year, 2, 20),
                Ticker = "AAPL",
                CompanyName = "Apple Inc",
                Timing = "AfterMarket",
                EstimatedEps = 2.35m,
                PreviousEps = 2.18m
            },
            new EarningsEventDto
            {
                Date = new DateTime(today.Year, 2, 20),
                Ticker = "AMZN",
                CompanyName = "Amazon.com",
                Timing = "AfterMarket",
                EstimatedEps = 1.15m,
                PreviousEps = 0.98m
            },
            new EarningsEventDto
            {
                Date = new DateTime(today.Year, 2, 21),
                Ticker = "DE",
                CompanyName = "Deere & Company",
                Timing = "BeforeMarket",
                EstimatedEps = 5.20m,
                PreviousEps = 4.85m
            }
        };

        var result = events
            .Where(e => e.Date >= from.Date && e.Date <= to.Date)
            .OrderBy(e => e.Date)
            .ToList();

        return Task.FromResult(result);
    }
}
