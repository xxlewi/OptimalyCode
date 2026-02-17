using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockFundamentalService : IFundamentalService
{
    public Task<FundamentalData?> GetFundamentalsAsync(int instrumentId, CancellationToken ct = default)
    {
        return Task.FromResult<FundamentalData?>(null);
    }

    public Task<List<FundamentalData>> GetEarningsHistoryAsync(int instrumentId, int quarters = 4, CancellationToken ct = default)
    {
        return Task.FromResult(new List<FundamentalData>());
    }
}
