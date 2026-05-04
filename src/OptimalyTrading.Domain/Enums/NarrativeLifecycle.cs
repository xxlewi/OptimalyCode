namespace OptimalyTrading.Domain.Enums;

/// <summary>
/// Životní cyklus narrative kategorie.
/// EMERGENCE → GROWTH → PEAK → DECLINE → DEATH (per docs/01-DETEKCE/07-narrative-rotace.md).
/// Multiplier se odvozuje z lifecycle stage (Growth/Peak = bonus, Decline/Death = penalty).
/// </summary>
public enum NarrativeLifecycle
{
    /// <summary>Žádná data — neutral 1.0×.</summary>
    Unknown = 0,

    /// <summary>Brand new kategorie, málo tokenů ale rostoucí trend → 1.3× (rising).</summary>
    Emergence = 1,

    /// <summary>Sustained growth, dominant nebo top 2 → 1.5× (dominant) / 1.3× (rising).</summary>
    Growth = 2,

    /// <summary>Stagnace na high volume → 1.0× (neutral).</summary>
    Peak = 3,

    /// <summary>Volume klesá, kapitál odtéká → 0.85× (fading).</summary>
    Decline = 4,

    /// <summary>Mrtvá kategorie, žádný organic flow → 0.7× (dead).</summary>
    Death = 5
}
