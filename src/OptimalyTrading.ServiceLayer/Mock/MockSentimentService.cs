using OptimalyTrading.Domain.Interfaces;
using OptimalyTrading.Domain.Models;
using System.Text.Json;

namespace OptimalyTrading.ServiceLayer.Mock;

public class MockSentimentService : ISentimentService
{
    public Task<SentimentScore?> GetSentimentAsync(int instrumentId, CancellationToken ct = default)
    {
        if (instrumentId == 1) // NVDA
        {
            var sources = new[]
            {
                new
                {
                    Name = "News headlines",
                    Sentiment = 65m,
                    Count = 45,
                    Trend = "Rostoucí"
                },
                new
                {
                    Name = "Analyst ratings",
                    Sentiment = 80m,
                    Count = 12,
                    Trend = "Stabilní"
                },
                new
                {
                    Name = "Social media",
                    Sentiment = 55m,
                    Count = 1250,
                    Trend = "Rostoucí"
                },
                new
                {
                    Name = "SEC Filings",
                    Sentiment = 40m,
                    Count = 3,
                    Trend = "Stabilní"
                }
            };

            var sourcesJson = JsonSerializer.Serialize(sources);

            var summary = "Poslední zprávy:\n" +
                         "• NVIDIA beats earnings expectations, AI demand surges (+0.9)\n" +
                         "• Data center revenue up 400% YoY (+0.8)\n" +
                         "• Jensen Huang sells $100M in shares (-0.3)";

            return Task.FromResult<SentimentScore?>(new SentimentScore
            {
                Id = 1,
                InstrumentId = 1,
                Score = 70m, // +0.7 na škále -1 až +1 => 70 na škále -100 až +100
                SourcesJson = sourcesJson,
                Summary = summary,
                CalculatedAt = DateTime.UtcNow
            });
        }

        // Pro ostatní instrumenty zatím null
        return Task.FromResult<SentimentScore?>(null);
    }

    public Task<string> GetSummaryAsync(int instrumentId, CancellationToken ct = default)
    {
        if (instrumentId == 1) // NVDA
        {
            return Task.FromResult("Velmi pozitivní sentiment (+0.7). AI narrativ zůstává silný, earnings překonaly očekávání.");
        }

        return Task.FromResult(string.Empty);
    }
}
