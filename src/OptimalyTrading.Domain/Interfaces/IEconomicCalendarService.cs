using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface IEconomicCalendarService
{
    Task<List<EconomicEvent>> GetUpcomingEventsAsync(int days = 7, CancellationToken ct = default);
}
