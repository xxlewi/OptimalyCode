namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Market regime snapshot — agregát "co dělal trh za rolling window".
/// MarketRegimeAggregator zapisuje 1× per (window_hours) každých 15 minut.
/// Slouží jako vstup pro AdaptiveCalibrator (Phase 3) a Market Regime UI (Phase 1).
/// </summary>
public sealed class MarketRegimeSnapshotEntity
{
    public long Id { get; set; }

    /// <summary>Čas snapshotu (UTC). Kombinuje s WindowHours pro unikátní timeline.</summary>
    public DateTime SnapshotAtUtc { get; set; }

    /// <summary>Délka rolling okna (1 / 6 / 24 / 168). Snapshots paralelně pro každé okno.</summary>
    public int WindowHours { get; set; }

    // === Detection funnel ===

    /// <summary>Kolik tokenů detekováno (Pump Portal create) v okně. Useful pro detection rate.</summary>
    public int TokensDetected { get; set; }

    /// <summary>Kolik V1 checks proběhlo v okně.</summary>
    public int V1Checked { get; set; }

    /// <summary>Kolik z V1 prošlo (pass = ne fail).</summary>
    public int V1Passed { get; set; }

    /// <summary>V2 checks v okně.</summary>
    public int V2Checked { get; set; }

    /// <summary>V3 checks v okně.</summary>
    public int V3Checked { get; set; }

    /// <summary>V4 checks v okně (raw count).</summary>
    public int V4Checked { get; set; }

    /// <summary>V4 checks s validovaným outcome (Pump/Neutral/Dump/Unknown — všechny &gt; 0).</summary>
    public int V4Validated { get; set; }

    /// <summary>V4 checks klasifikované jako Pump.</summary>
    public int V4PumpCount { get; set; }

    /// <summary>V4 checks klasifikované jako Dump (vč. dead Dumpů).</summary>
    public int V4DumpCount { get; set; }

    /// <summary>V4 checks klasifikované jako Neutral.</summary>
    public int V4NeutralCount { get; set; }

    /// <summary>V5 checks v okně.</summary>
    public int V5Checked { get; set; }

    /// <summary>V6 checks v okně.</summary>
    public int V6Checked { get; set; }

    // === Decision funnel ===

    /// <summary>Decisions logged v okně.</summary>
    public int DecisionsLogged { get; set; }

    /// <summary>Decisions s FinalScore ≥ 60 (Watch+).</summary>
    public int DecisionsWatch { get; set; }

    /// <summary>Decisions s FinalScore ≥ 75 (Buy+).</summary>
    public int DecisionsBuy { get; set; }

    /// <summary>Decisions s FinalScore ≥ 100 (StrongBuy).</summary>
    public int DecisionsStrongBuy { get; set; }

    // === Peak ROI distribution (z V4 outcomes Pump/Neutral, kde delta > -100%) ===

    /// <summary>P50 (median) peak multi (CurrentMc / EntryMc) napříč Pump/Neutral V4 verdikty.</summary>
    public decimal PeakMultiP50 { get; set; }

    /// <summary>P75 peak multi.</summary>
    public decimal PeakMultiP75 { get; set; }

    /// <summary>P90 peak multi.</summary>
    public decimal PeakMultiP90 { get; set; }

    /// <summary>Max peak multi v okně.</summary>
    public decimal PeakMultiMax { get; set; }

    /// <summary>Pump rate % = pump count / total validated × 100.</summary>
    public decimal PumpRatePct { get; set; }

    /// <summary>Dead-rate % = V4 records co dostaly delta=-100 (token bez likvidity 30-90 min po checku).</summary>
    public decimal DeadDumpRatePct { get; set; }

    // === Position outcomes (z positions co byly otevřené v okně) ===

    /// <summary>Pozice uzavřené v okně.</summary>
    public int PositionsClosed { get; set; }

    /// <summary>Pozice s pozitivním realized PnL.</summary>
    public int PositionsWinners { get; set; }

    /// <summary>Position win rate % = winners / closed × 100.</summary>
    public decimal PositionWinRatePct { get; set; }

    /// <summary>Total realized P&amp;L (USD) v okně.</summary>
    public decimal RealizedPnLUsd { get; set; }

    // === Sample size hint ===

    /// <summary>Celkový sample size pro statistický confidence (rough = V4Validated).</summary>
    public int SampleSize { get; set; }

    /// <summary>JSON s rozšířenými metrikami pro budoucí extension bez migrace.</summary>
    public string RawJson { get; set; } = "{}";
}
