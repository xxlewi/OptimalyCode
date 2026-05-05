using OptimalyTrading.Application.Interfaces;

namespace OptimalyTrading.Infrastructure.Strategies;

/// <summary>
/// DI-driven registry: vezme všechny <see cref="IStrategy"/> z DI a vystaví je read-only.
/// Phase 8.1: prázdné (žádné strategie ještě registrované). 8.2+ přidávají SmartMoneyFollow,
/// ReputationGate, Cluster.
/// </summary>
public sealed class StrategyRegistry : IStrategyRegistry
{
    public StrategyRegistry(IEnumerable<IStrategy> strategies)
    {
        All = strategies.ToList();
        Enabled = All.Where(s => s.Enabled).ToList();
    }

    public IReadOnlyList<IStrategy> All { get; }

    public IReadOnlyList<IStrategy> Enabled { get; }
}
