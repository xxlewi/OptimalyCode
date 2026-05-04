using OptimalyTrading.Application.Models;

namespace OptimalyTrading.Application.Interfaces;

public interface IV4VelocityService
{
    /// <summary>Spočítá V4 velocity score pro daný mint na základě tradů z DB.</summary>
    Task<V4VelocityCheckResult> CheckAsync(string mint, CancellationToken ct = default);
}
