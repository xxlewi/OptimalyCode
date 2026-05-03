namespace OptimalyTrading.Domain.Enums;

/// <summary>Hodnocení správnosti našeho rozhodnutí post-hoc, podle skutečného peak outcome.</summary>
public enum DecisionRating
{
    /// <summary>Ještě nemáme dost dat (token je čerstvý).</summary>
    Pending,

    /// <summary>Koupili jsme a vydělali (≥ 2× nebo P&L > 0).</summary>
    CorrectBuy,

    /// <summary>Koupili jsme a prohráli — false positive, naše BUY logika selhala.</summary>
    FailedBuy,

    /// <summary>Skipnuli/dropli jsme a token umřel (peak < 2×) — správné rozhodnutí.</summary>
    CorrectSkip,

    /// <summary>Skipnuli/dropli jsme ALE token udělal 10×+ — MISSED GEM, false negative, klíčová lekce.</summary>
    MissedGem
}
