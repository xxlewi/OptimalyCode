namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// "Co bychom byli koupili" log — řádek se zapíše když TokenProfile poprvé přejde do Signal status.
/// Bez execution layeru je to simulace decisions, ale s post-hoc rated outcomes (peak multiplier 1h/4h/24h)
/// poskytuje hit rate analytics pro tunování thresholds (per docs/01-DETEKCE/99-scoring-algoritmus.md).
///
/// Idempotence: jen 1 decision per mint (první přechod do Signal). Pozdější rescoring nepřidá další.
/// </summary>
public sealed class DecisionLogEntity
{
    public long Id { get; set; }

    /// <summary>Token mint (unique — 1 decision per mint).</summary>
    public string Mint { get; set; } = "";

    /// <summary>Symbol/ticker v moment decision (pro UI bez extra lookup).</summary>
    public string Symbol { get; set; } = "";

    /// <summary>Name v moment decision.</summary>
    public string Name { get; set; } = "";

    /// <summary>Dev wallet v moment decision.</summary>
    public string DevWallet { get; set; } = "";

    /// <summary>Čas přechodu TokenProfile do Signal status.</summary>
    public DateTime DecidedAtUtc { get; set; }

    /// <summary>Čas kdy byl token poprvé detekován (FirstSeenAtUtc).</summary>
    public DateTime DetectedAtUtc { get; set; }

    /// <summary>Action v moment decision: 1=Buy, 2=StrongBuy, 3=Watch (nikdy Skip/Disqualified — ty se neukládají).</summary>
    public int Action { get; set; }

    // === Score snapshot v moment decision ===
    public int V2Score { get; set; }
    public int V3Score { get; set; }
    public int V4Score { get; set; }
    public int V5Score { get; set; }
    public int V6Score { get; set; }

    /// <summary>NarrativeCategory enum int (0=None).</summary>
    public int Narrative { get; set; }

    public decimal NarrativeMultiplier { get; set; }

    /// <summary>Subtotal před multiplierem 0-115.</summary>
    public int Subtotal { get; set; }

    /// <summary>FinalScore 0-150 v moment decision.</summary>
    public int FinalScore { get; set; }

    // === Market context ===

    /// <summary>Market cap (SOL) v moment decision — pro peak multiplier kalkulaci.</summary>
    public decimal MarketCapSolAtDecision { get; set; }

    // === Outcome (DecisionOutcomeRater plní zpětně po 1h/4h/24h) ===

    /// <summary>Peak market cap multiplier po 1h. Null = ještě neověřeno.</summary>
    public decimal? PeakMultiplier1h { get; set; }

    /// <summary>Peak po 4h.</summary>
    public decimal? PeakMultiplier4h { get; set; }

    /// <summary>Peak po 24h.</summary>
    public decimal? PeakMultiplier24h { get; set; }

    /// <summary>Čas posledního rating update.</summary>
    public DateTime? RatedAtUtc { get; set; }

    /// <summary>DecisionRating enum: 0=Pending, 1=CorrectBuy, 2=FailedBuy, 3=CorrectSkip, 4=MissedGem.</summary>
    public int Rating { get; set; }
}
