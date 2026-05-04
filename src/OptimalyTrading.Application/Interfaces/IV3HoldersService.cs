using OptimalyTrading.Application.Models;

namespace OptimalyTrading.Application.Interfaces;

public interface IV3HoldersService
{
    Task<V3HoldersCheckResult> CheckAsync(string mint, string devWallet, string bondingCurveKey, CancellationToken ct = default);
}
