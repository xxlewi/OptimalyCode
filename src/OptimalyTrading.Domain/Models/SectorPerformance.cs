namespace OptimalyTrading.Domain.Models;

public class SectorPerformance
{
    public int Id { get; set; }
    public string SectorName { get; set; } = string.Empty;
    public string ETFTicker { get; set; } = string.Empty;
    public decimal ChangePercent { get; set; }
    public decimal Momentum { get; set; }
    public DateTime Timestamp { get; set; }
}
