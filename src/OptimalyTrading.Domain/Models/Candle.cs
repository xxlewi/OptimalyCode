using System;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Domain.Interfaces;

namespace OptimalyTrading.Domain.Models;

public class Candle
{
    public int Id { get; set; }
    public int InstrumentId { get; set; }
    public DateTime Timestamp { get; set; }
    public Timeframe Timeframe { get; set; }
    public decimal Open { get; set; }
    public decimal High { get; set; }
    public decimal Low { get; set; }
    public decimal Close { get; set; }
    public long Volume { get; set; }

    public Instrument? Instrument { get; set; }
}
