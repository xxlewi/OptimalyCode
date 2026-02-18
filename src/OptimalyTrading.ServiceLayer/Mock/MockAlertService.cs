using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockAlertService : IAlertService
{
    private readonly List<Alert> _alerts;

    public MockAlertService()
    {
        var now = DateTime.Now;

        _alerts = new List<Alert>
        {
            new Alert
            {
                Id = 1,
                Message = "NFLX prosel Fallen Angel filtrem",
                Channel = AlertChannel.Dashboard,
                Status = "new",
                TriggeredAt = now.AddHours(-2),
                ReadAt = null,
                InstrumentId = null
            },
            new Alert
            {
                Id = 2,
                Message = "CPI data za 2 hodiny (dnes 14:30 CET)",
                Channel = AlertChannel.Dashboard,
                Status = "new",
                TriggeredAt = now.AddMinutes(-30),
                ReadAt = null,
                InstrumentId = null
            },
            new Alert
            {
                Id = 3,
                Message = "AAPL earnings pristi tyden (20.2.)",
                Channel = AlertChannel.Dashboard,
                Status = "new",
                TriggeredAt = now.AddHours(-5),
                ReadAt = null,
                InstrumentId = null
            }
        };
    }

    public Task<List<Alert>> GetAlertsAsync(bool unreadOnly = false, CancellationToken ct = default)
    {
        var result = unreadOnly
            ? _alerts.Where(a => a.ReadAt == null).OrderByDescending(a => a.TriggeredAt).ToList()
            : _alerts.OrderByDescending(a => a.TriggeredAt).ToList();

        return Task.FromResult(result);
    }

    public Task CreateAlertAsync(Alert alert, CancellationToken ct = default)
    {
        alert.Id = _alerts.Count > 0 ? _alerts.Max(a => a.Id) + 1 : 1;
        _alerts.Add(alert);
        return Task.CompletedTask;
    }

    public Task MarkReadAsync(int alertId, CancellationToken ct = default)
    {
        var alert = _alerts.FirstOrDefault(a => a.Id == alertId);
        if (alert != null)
        {
            alert.ReadAt = DateTime.Now;
            alert.Status = "read";
        }
        return Task.CompletedTask;
    }
}
