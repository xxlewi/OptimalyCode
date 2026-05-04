using OptimalyTrading.Application.Models;

namespace OptimalyTrading.Application.Interfaces;

public interface IV1SecurityCheckService
{
    Task<V1SecurityCheckResult> CheckAsync(string mint, string bondingCurveKey, CancellationToken ct = default);
}
