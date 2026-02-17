using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockSentimentService : ISentimentService
{
    public Task<SentimentScore?> GetSentimentAsync(int instrumentId, CancellationToken ct = default)
    {
        return Task.FromResult<SentimentScore?>(null);
    }

    public Task<string> GetSummaryAsync(int instrumentId, CancellationToken ct = default)
    {
        return Task.FromResult(string.Empty);
    }
}
