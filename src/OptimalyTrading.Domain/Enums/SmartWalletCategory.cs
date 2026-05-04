namespace OptimalyTrading.Domain.Enums;

/// <summary>
/// Kategorie smart money walletu — různá váha pro V5 score.
/// </summary>
public enum SmartWalletCategory
{
    /// <summary>Neznámé / generic (default).</summary>
    Unknown = 0,

    /// <summary>Klíčový opinion leader (Twitter influencer s velkou audience).</summary>
    Kol = 1,

    /// <summary>Whale wallet (>100 SOL portfolio, dlouhodobě profitable).</summary>
    Whale = 2,

    /// <summary>Smart money (proven track record na pump.fun, vysoký winrate).</summary>
    SmartMoney = 3,

    /// <summary>Top sniper (rychlé buys s win history, potenciálně bot).</summary>
    Sniper = 4,

    /// <summary>Pump.fun developer co vytvoří tokeny — opačný signál (negative).</summary>
    Developer = 5
}
