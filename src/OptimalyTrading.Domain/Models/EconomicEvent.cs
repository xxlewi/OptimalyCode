namespace OptimalyTrading.Domain.Models;

public class EconomicEvent
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateTime EventDateTime { get; set; }
    public string Impact { get; set; } = string.Empty;
    public string Currency { get; set; } = string.Empty;
    public string? Actual { get; set; }
    public string? Forecast { get; set; }
    public string? Previous { get; set; }
}
