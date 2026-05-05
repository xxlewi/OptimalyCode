using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Application.Interfaces;

/// <summary>
/// Trading executor. Default DryRunExecutionService = log + persist position bez reálných tradeů.
/// Real implementation (PumpPortalLightningExecutor) bude opt-in přes config.
/// </summary>
public interface IExecutionService
{
    /// <summary>Mode (DryRun/Real/Manual) — pro UI badge.</summary>
    int ExecutionMode { get; }

    /// <summary>Buy execution. Vrátí PositionEntity (vždy Open status).</summary>
    Task<PositionEntity?> BuyAsync(DecisionLogEntity decision, decimal investedSol, CancellationToken ct = default);

    /// <summary>Sell percentage (0-100) of open position. Updates RealizedPnL.</summary>
    Task SellAsync(PositionEntity position, decimal percentToSell, string reason, CancellationToken ct = default);
}
