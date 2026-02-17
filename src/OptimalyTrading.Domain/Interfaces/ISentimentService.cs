using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.Domain.Interfaces;

public interface ISentimentService
{
    Task<SentimentScore?> GetSentimentAsync(int instrumentId, CancellationToken ct = default);

    Task<string> GetSummaryAsync(int instrumentId, CancellationToken ct = default);
}
