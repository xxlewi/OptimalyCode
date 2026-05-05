using OptimalyTrading.Application.Models;

namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// In-memory broadcast bus pro <see cref="TokenSignal"/>. Implementace: Channel&lt;TokenSignal&gt;
/// (single-consumer; pokud bude potřeba multi-consumer s independent backlogs, refaktor na
/// per-subscriber Channel).
///
/// Producent (strategie) volá <see cref="PublishAsync"/>. Konzument
/// (StrategySignalConsumerWorker) iteruje přes <see cref="ReadAllAsync"/>.
/// </summary>
public interface ITokenSignalBus
{
    /// <summary>Vloží signál do fronty. Non-blocking pro unbounded channel.</summary>
    ValueTask PublishAsync(TokenSignal signal, CancellationToken ct = default);

    /// <summary>Stream signálů — konzument iteruje až do shutdownu.</summary>
    IAsyncEnumerable<TokenSignal> ReadAllAsync(CancellationToken ct = default);
}
