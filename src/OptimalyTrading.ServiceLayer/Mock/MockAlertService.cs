using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockAlertService : IAlertService
{
    public Task<List<Alert>> GetAlertsAsync(bool unreadOnly = false, CancellationToken ct = default)
    {
        return Task.FromResult(new List<Alert>());
    }

    public Task CreateAlertAsync(Alert alert, CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }

    public Task MarkReadAsync(int alertId, CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
