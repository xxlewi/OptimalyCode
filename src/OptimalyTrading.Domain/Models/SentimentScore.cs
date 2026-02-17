namespace OptimalyTrading.Domain.Models;

public class SentimentScore
{
    public int Id { get; set; }

    public int InstrumentId { get; set; }

    /// <summary>
    /// Sentiment score: -100 (velmi negativní) až +100 (velmi pozitivní)
    /// </summary>
    public decimal Score { get; set; }

    /// <summary>
    /// Serialized list of sentiment sources (JSON)
    /// </summary>
    public string SourcesJson { get; set; } = string.Empty;

    public string? Summary { get; set; }

    public DateTime CalculatedAt { get; set; }

    // Navigation property
    public Instrument? Instrument { get; set; }
}
