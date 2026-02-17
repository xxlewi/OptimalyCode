using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockScreenService : IScreenService
{
    public Task<List<ScreenConfig>> GetConfigsAsync(CancellationToken ct = default)
    {
        return Task.FromResult(new List<ScreenConfig>());
    }

    public Task SaveConfigAsync(ScreenConfig config, CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }

    public Task<List<ScreenResult>> RunScreenAsync(int screenConfigId, CancellationToken ct = default)
    {
        return Task.FromResult(new List<ScreenResult>());
    }
}
