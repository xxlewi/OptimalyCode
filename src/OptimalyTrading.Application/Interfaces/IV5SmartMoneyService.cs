using OptimalyTrading.Application.Models;

namespace OptimalyTrading.Application.Interfaces;

public interface IV5SmartMoneyService
{
    /// <summary>Spočítá V5 Smart Money score pro daný mint — kolik smart wallets koupilo.</summary>
    Task<V5SmartMoneyCheckResult> CheckAsync(string mint, CancellationToken ct = default);
}
