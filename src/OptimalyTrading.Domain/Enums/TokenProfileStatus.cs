namespace OptimalyTrading.Domain.Enums;

/// <summary>
/// Klasifikace tokenu podle FinalScore.
/// </summary>
public enum TokenProfileStatus
{
    /// <summary>Score < 30 — neobchodovat.</summary>
    Skip = 0,

    /// <summary>Score 30-59 — sledovat, nekupovat (potenciál ale nedostatek confirmations).</summary>
    Watch = 1,

    /// <summary>Score 60+ — potential buy candidate (kombinace pozitivních signálů).</summary>
    Signal = 2
}
