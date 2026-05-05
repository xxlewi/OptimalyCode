using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Notifier pro Phase 7 Production alerts — Discord webhook + Telegram bot.
/// Volá se po insertu nového Decision (Signal/StrongBuy/Buy/Watch) v TokenProfileAggregator.
/// </summary>
public interface IAlertNotifier
{
    /// <summary>Pošle alert pro decision. Žádný throw — notifier vlastní error handling.</summary>
    Task NotifyDecisionAsync(DecisionLogEntity decision, CancellationToken ct = default);

    /// <summary>True pokud aspoň jeden kanál (Discord/Telegram) je enabled.</summary>
    bool IsEnabled { get; }
}
