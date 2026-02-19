#nullable enable

namespace OptimalyTrading.DTO;

public record SentimentDto
{
    public double OverallScore { get; init; }
    public string OverallCategory { get; init; } = "";
    public List<SentimentSourceDto> Sources { get; init; } = new();
    public List<SentimentNewsDto> RecentNews { get; init; } = new();

    public int ScorePercent => (int)((OverallScore + 1.0) / 2.0 * 100);

    public string ScoreColor
    {
        get
        {
            if (OverallScore >= 0.5) return "#2fb344";
            if (OverallScore >= 0.2) return "#84cc16";
            if (OverallScore >= -0.2) return "#f59e0b";
            if (OverallScore >= -0.5) return "#f97316";
            return "#dc2626";
        }
    }
}

public record SentimentSourceDto
{
    public string Name { get; init; } = "";
    public double Score { get; init; }
    public int Count { get; init; }
    public SentimentTrend Trend { get; init; }
}

public record SentimentNewsDto
{
    public string Title { get; init; } = "";
    public double Score { get; init; }
    public DateTime PublishedAt { get; init; }
}

public enum SentimentTrend
{
    Rostoucí,
    Klesající,
    Stabilní
}
