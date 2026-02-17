using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockEconomicCalendarService : IEconomicCalendarService
{
    public Task<List<EconomicEvent>> GetUpcomingEventsAsync(int days = 7, CancellationToken ct = default)
    {
        return Task.FromResult(new List<EconomicEvent>());
    }
}
