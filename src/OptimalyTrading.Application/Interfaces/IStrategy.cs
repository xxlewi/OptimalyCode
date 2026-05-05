namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Phase 8.1 foundation. Strategie produkuje TokenSignaly do ITokenSignalBus.
///
/// Implementace běží jako <see cref="Microsoft.Extensions.Hosting.IHostedService"/> nebo se volá
/// z jiného workeru. IStrategy slouží primárně jako *registrace* — meta-info pro routing,
/// UI dashboard, enable/disable per config a strategy registry.
///
/// Aktuálně registrované strategie (postupně přibývají v Phase 8.2-8.4):
///  - score              — legacy V1-V6 score path (default, baseline)
///  - smart-follow       — Smart Money Follow (Phase 8.2)
///  - reputation-gate    — Reputation Gate (Phase 8.3)
///  - cluster            — Cluster Sniper (Phase 8.4)
/// </summary>
public interface IStrategy
{
    /// <summary>Stable identifier — používá se pro DB (StrategyName), UI badges, config keys.</summary>
    string Name { get; }

    /// <summary>Lidsky čitelný popis pro UI dashboard.</summary>
    string Description { get; }

    /// <summary>Aktuální stav (config-driven). Disabled strategy se nepřidá do active rotation.</summary>
    bool Enabled { get; }
}
