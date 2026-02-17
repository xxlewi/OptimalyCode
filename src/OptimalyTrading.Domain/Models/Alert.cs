using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.Models;

public class Alert
{
    public int Id { get; set; }

    public int? InstrumentId { get; set; }

    public AlertChannel Channel { get; set; }

    public string Message { get; set; } = string.Empty;

    public string Status { get; set; } = "new";

    public DateTime TriggeredAt { get; set; }

    public DateTime? ReadAt { get; set; }

    public Instrument? Instrument { get; set; }
}
