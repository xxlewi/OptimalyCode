namespace OptimalyTrading.Domain.Models;

public class ScreenResult
{
    public int Id { get; set; }

    public int ScreenConfigId { get; set; }

    public int InstrumentId { get; set; }

    /// <summary>
    /// Result score (0-100)
    /// </summary>
    public decimal Score { get; set; }

    /// <summary>
    /// Detailed metrics that led to this result (JSON)
    /// </summary>
    public string MetricsJson { get; set; } = string.Empty;

    public DateTime ScreenedAt { get; set; }

    // Navigation properties
    public ScreenConfig? ScreenConfig { get; set; }

    public Instrument? Instrument { get; set; }
}
