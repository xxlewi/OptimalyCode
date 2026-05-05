namespace OptimalyTrading.Domain.Enums;

/// <summary>
/// Klasifikace V4 score po 1h validation. Slouží k self-backtestu accuracy
/// per score threshold — uvidíme jestli vysoký score koreloval s pump.
/// </summary>
public enum V4OutcomeStatus
{
    /// <summary>Default state — backtest worker ho ještě nezpracoval.</summary>
    NotValidated = 0,

    /// <summary>MC vzrostl o ≥30% — token "pumped".</summary>
    Pump = 1,

    /// <summary>MC v rozmezí -30% až +30% — neutral.</summary>
    Neutral = 2,

    /// <summary>MC kleslo o ≥30% — token "dumped" / rugged.</summary>
    Dump = 3,

    /// <summary>Validation proběhla, ale data nedostupná (token přestal obchodovat, MC=0 po 1h).
    /// Důležité: hodnota není 0, aby V4BacktestWorker znovu nepickoval validované záznamy.</summary>
    Unknown = 4
}
