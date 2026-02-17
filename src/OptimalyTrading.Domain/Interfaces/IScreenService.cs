using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface IScreenService
{
    Task<List<ScreenConfig>> GetConfigsAsync(CancellationToken ct = default);

    Task SaveConfigAsync(ScreenConfig config, CancellationToken ct = default);

    Task<List<ScreenResult>> RunScreenAsync(int screenConfigId, CancellationToken ct = default);
}
