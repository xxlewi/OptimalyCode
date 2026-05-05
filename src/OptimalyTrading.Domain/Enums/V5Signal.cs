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
    Exception = 1 << 13,

    // === Phase D: Network aggregator signals ===

    /// <summary>3+ wallets z meaningful clusters (≥3 shared tokens) koupili tento token (+2).</summary>
    ClusterBuying = 1 << 14,

    /// <summary>5+ cluster members buying — strong organized signal (+3, replaces ClusterBuying).</summary>
    StrongClusterBuying = 1 << 15,

    /// <summary>Token similar (jaccard ≥ 0.05) k tokenu s Pump outcome — follow-the-money (+2).</summary>
    PumpFollowSignal = 1 << 16,

    /// <summary>Dev wallet je v rug ring (3+ devs funded stejným zdrojem) — strong negative (-3).</summary>
    RugRingMember = 1 << 17,

    /// <summary>Smart buyers mají avg PerformanceScore ≥ 50 — proven winners cluster (+1).</summary>
    HighPerfCluster = 1 << 18,

    /// <summary>Smart buyers mají avg PerformanceScore ≥ 75 — elite cluster (+2 nahrazuje HighPerfCluster).</summary>
    ElitePerfCluster = 1 << 19
}
