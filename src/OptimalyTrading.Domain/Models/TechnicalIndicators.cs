using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.Models;

public class TechnicalIndicators
{
    public int Id { get; set; }
    public int InstrumentId { get; set; }
    public DateTime Timestamp { get; set; }
    public Timeframe Timeframe { get; set; }

    public decimal? RSI { get; set; }
    public decimal? MACD { get; set; }
    public decimal? MACDSignal { get; set; }
    public decimal? MACDHistogram { get; set; }
    public decimal? SMA20 { get; set; }
    public decimal? SMA50 { get; set; }
    public decimal? SMA200 { get; set; }
    public decimal? EMA12 { get; set; }
    public decimal? EMA26 { get; set; }
    public decimal? BBUpper { get; set; }
    public decimal? BBMiddle { get; set; }
    public decimal? BBLower { get; set; }
    public decimal? ATR { get; set; }
    public decimal? ADX { get; set; }

    public Instrument? Instrument { get; set; }
}
