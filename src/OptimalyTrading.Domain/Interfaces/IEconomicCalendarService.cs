using OptimalyTrading.Domain.DTOs;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface IEconomicCalendarService
{
    Task<List<EconomicEvent>> GetUpcomingEventsAsync(int days = 7, CancellationToken ct = default);
    Task<List<EarningsEventDto>> GetEarningsCalendar(DateTime from, DateTime to, CancellationToken ct = default);
}
