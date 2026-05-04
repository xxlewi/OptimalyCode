using OptimalyTrading.Application.Models;

namespace OptimalyTrading.Application.Interfaces;

public interface IV2DevWalletService
{
    Task<V2DevWalletCheckResult> CheckAsync(string mint, string devWallet, CancellationToken ct = default);
}
