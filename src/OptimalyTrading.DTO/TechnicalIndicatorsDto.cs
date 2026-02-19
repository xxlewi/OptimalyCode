#nullable enable

using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.DTO;

public record TechnicalIndicatorsDto
{
    public Dictionary<Timeframe, IndicatorValue> RsiValues { get; init; } = new();
    public Dictionary<Timeframe, IndicatorValue> MacdValues { get; init; } = new();
    public Dictionary<Timeframe, IndicatorValue> AdxValues { get; init; } = new();
    public Dictionary<Timeframe, IndicatorValue> Sma20Values { get; init; } = new();
    public Dictionary<Timeframe, IndicatorValue> Sma50Values { get; init; } = new();
    public Dictionary<Timeframe, IndicatorValue> Sma200Values { get; init; } = new();
    public Dictionary<Timeframe, IndicatorValue> BollingerBandsValues { get; init; } = new();
    public Dictionary<Timeframe, IndicatorValue> AtrValues { get; init; } = new();
    public Dictionary<Timeframe, IndicatorValue> StochasticValues { get; init; } = new();

    public IndicatorValue? GetIndicatorForTimeframe(string indicatorName, Timeframe timeframe)
    {
        var dictionary = indicatorName switch
        {
            "RSI" => RsiValues,
            "MACD" => MacdValues,
            "ADX" => AdxValues,
            "SMA20" => Sma20Values,
            "SMA50" => Sma50Values,
            "SMA200" => Sma200Values,
            "BollingerBands" => BollingerBandsValues,
            "ATR" => AtrValues,
            "Stochastic" => StochasticValues,
            _ => null
        };

        return dictionary?.TryGetValue(timeframe, out var value) == true ? value : null;
    }

    public record IndicatorValue
    {
        public double Value { get; init; }
        public SignalDirection Signal { get; init; }
        public string Reason { get; init; } = "";

        public string SignalBadgeClass => Signal switch
        {
            SignalDirection.Long => "badge bg-success",
            SignalDirection.Short => "badge bg-danger",
            SignalDirection.Neutral => "badge bg-secondary",
            _ => "badge bg-secondary"
        };
    }
}
