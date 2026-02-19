namespace OptimalyTrading.Domain.Models;

public class InsiderTrade
{
    public int Id { get; set; }
    public int InstrumentId { get; set; }
    public DateTime Date { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TradeType { get; set; } = string.Empty;
    public long Shares { get; set; }
    public decimal Price { get; set; }
    public DateTime CreatedAt { get; set; }

    public Instrument? Instrument { get; set; }
}
