namespace OptimalyTrading.Domain.Interfaces;

public interface ICorrelationService
{
    Task<Dictionary<string, Dictionary<string, decimal>>> GetMatrixAsync(List<int> instrumentIds, CancellationToken ct = default);

    Task<decimal> GetPairCorrelationAsync(int instrumentId1, int instrumentId2, CancellationToken ct = default);
}
