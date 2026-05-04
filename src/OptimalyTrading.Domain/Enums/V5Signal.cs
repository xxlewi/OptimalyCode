namespace OptimalyTrading.Domain.Enums;

/// <summary>
/// V5 Smart Money signaly. Flags = víc signal = silnější buy konfirmace.
/// Score 0-10 (vyšší = víc smart wallets koupilo, sumovaná váha).
/// </summary>
[Flags]
public enum V5Signal
{
    None = 0,

    /// <summary>1+ KOL koupil (váha 2 každý).</summary>
    KolBuying = 1 << 0,

    /// <summary>1+ Whale koupil (váha 3 každý).</summary>
    WhaleBuying = 1 << 1,

    /// <summary>1+ SmartMoney wallet koupil (váha 3 každý).</summary>
    SmartMoneyBuying = 1 << 2,

    /// <summary>1+ Sniper koupil (váha 1 — early ale risk-prone).</summary>
    SniperBuying = 1 << 3,

    /// <summary>2+ smart wallets koupili — clustering signal (silný).</summary>
    Cluster = 1 << 4,

    /// <summary>3+ smart wallets koupili — strong cluster.</summary>
    StrongCluster = 1 << 5,

    /// <summary>Smart wallet z kategorie Developer = známý rugger / serial creator. Negativní signal.</summary>
    KnownDeveloper = 1 << 6,

    /// <summary>Žádné smart wallet trades nedetekovány (default po prvním checku).</summary>
    NoSmartActivity = 1 << 12,

    /// <summary>Exception během DB query.</summary>
    Exception = 1 << 13
}
