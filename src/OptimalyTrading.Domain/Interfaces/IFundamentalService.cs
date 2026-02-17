using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface IFundamentalService
{
    Task<FundamentalData?> GetFundamentalsAsync(int instrumentId, CancellationToken ct = default);

    Task<List<FundamentalData>> GetEarningsHistoryAsync(int instrumentId, int quarters = 4, CancellationToken ct = default);
}
