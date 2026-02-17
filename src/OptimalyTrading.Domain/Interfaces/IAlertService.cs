using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface IAlertService
{
    Task<List<Alert>> GetAlertsAsync(bool unreadOnly = false, CancellationToken ct = default);

    Task CreateAlertAsync(Alert alert, CancellationToken ct = default);

    Task MarkReadAsync(int alertId, CancellationToken ct = default);
}
