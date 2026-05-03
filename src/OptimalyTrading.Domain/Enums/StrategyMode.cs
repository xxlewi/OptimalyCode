namespace OptimalyTrading.Domain.Enums;

public enum StrategyMode
{
    /// <summary>Konzervativní: $5/trade, -5% daily loss, 5 max concurrent, 3 SL streak.</summary>
    Conservative,

    /// <summary>Vyvážená: $7.50/trade, -10% daily loss, 10 max concurrent, 5 SL streak.</summary>
    Balanced,

    /// <summary>Agresivní: $15/trade, -20% daily loss, 20 max concurrent, 8 SL streak.</summary>
    Aggressive,

    /// <summary>Custom: vlastní hodnoty z UI inputů.</summary>
    Custom
}
