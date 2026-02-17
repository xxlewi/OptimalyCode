using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockSignalService : ISignalService
{
    public Task<List<Signal>> GetSignalsAsync(int? instrumentId = null, CancellationToken ct = default)
    {
        return Task.FromResult(new List<Signal>());
    }

    public Task<List<Signal>> GetHistoryAsync(int instrumentId, int count = 50, CancellationToken ct = default)
    {
        return Task.FromResult(new List<Signal>());
    }

    public Task<SignalStats> GetStatsAsync(CancellationToken ct = default)
    {
        return Task.FromResult(new SignalStats(0, 0, 0m));
    }
}
