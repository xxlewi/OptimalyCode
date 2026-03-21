using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.Models;

public class Signal
{
    public int Id { get; set; }

    public int InstrumentId { get; set; }

    public SignalDirection Direction { get; set; }

    /// <summary>
    /// Confidence level (0-100%)
    /// </summary>
    public decimal Confidence { get; set; }

    public decimal? StopLoss { get; set; }

    public decimal? TakeProfit { get; set; }

    public DateTime GeneratedAt { get; set; }

    public DateTime Timestamp { get; set; }

    /// <summary>
    /// Serialized list of modules that generated this signal (JSON)
    /// </summary>
    public string Modules { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public ScreenConfig ScreenConfig { get; set; } = null!;

    public SignalStatus Status { get; set; }

    // Navigation property
    public Instrument? Instrument { get; set; }
}
