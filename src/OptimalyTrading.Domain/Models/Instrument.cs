using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.Models;

public class Instrument
{
    public int Id { get; set; }

    public string Ticker { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public MarketType MarketType { get; set; }

    public string Exchange { get; set; } = string.Empty;

    // Navigation properties
    public ICollection<Signal>? Signals { get; set; }
}
