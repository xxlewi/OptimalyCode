using OptimalyTrading.Domain.Interfaces;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockCorrelationService : ICorrelationService
{
    public Task<Dictionary<string, Dictionary<string, decimal>>> GetMatrixAsync(List<int> instrumentIds, CancellationToken ct = default)
    {
        return Task.FromResult(new Dictionary<string, Dictionary<string, decimal>>());
    }

    public Task<decimal> GetPairCorrelationAsync(int instrumentId1, int instrumentId2, CancellationToken ct = default)
    {
        return Task.FromResult(0m);
    }
}
