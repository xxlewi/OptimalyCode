using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Aplikační fasáda pro V7 Narrative — kombinuje classifier + cached state.
/// Volá ji TokenProfileAggregator při výpočtu FinalScore.
/// </summary>
public interface INarrativeService
{
    /// <summary>
    /// Vrátí kategorii a multiplier (0.7-1.5) pro daný token.
    /// Multiplier 1.0 pokud kategorie = None nebo state ještě nebyl spočítán.
    /// </summary>
    Task<(NarrativeCategory Category, decimal Multiplier)> GetMultiplierAsync(
        string name, string symbol, CancellationToken ct = default);

    /// <summary>Latest snapshot per category — pro UI dashboard.</summary>
    Task<IReadOnlyDictionary<int, NarrativeStateEntity>> GetCurrentStateAsync(CancellationToken ct = default);
}
