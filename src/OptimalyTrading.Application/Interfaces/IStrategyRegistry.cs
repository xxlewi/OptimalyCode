namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Read-only registry pro UI / orchestrátor — zjišťuje které strategie jsou registrované.
/// Naplňuje se z DI (všechny <see cref="IStrategy"/> registrované přes AddSingleton).
/// </summary>
public interface IStrategyRegistry
{
    /// <summary>Všechny registrované strategie (včetně disabled — UI je chce zobrazit).</summary>
    IReadOnlyList<IStrategy> All { get; }

    /// <summary>Pouze aktuálně zapnuté strategie.</summary>
    IReadOnlyList<IStrategy> Enabled { get; }
}
