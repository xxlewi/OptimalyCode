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
}
