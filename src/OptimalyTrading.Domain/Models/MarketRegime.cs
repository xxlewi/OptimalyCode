using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.Models;

public class MarketRegime
{
    public int Id { get; set; }
    public MarketRegimeType RegimeType { get; set; }
    public decimal VIX { get; set; }
    public decimal VIXChange { get; set; }
    public decimal SPYValue { get; set; }
    public decimal SPYChange { get; set; }
    public decimal DXYValue { get; set; }
    public decimal DXYChange { get; set; }
    public DateTime Timestamp { get; set; }
    public string? Notes { get; set; }
}
