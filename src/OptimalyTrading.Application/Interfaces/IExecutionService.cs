using OptimalyTrading.Application.Models;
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

    /// <summary>Buy execution z DecisionLog (legacy score path). Vrátí PositionEntity (vždy Open status).</summary>
    Task<PositionEntity?> BuyAsync(DecisionLogEntity decision, decimal investedSol, CancellationToken ct = default);

    /// <summary>
    /// Phase 8.1+ buy z fast-track strategie (Smart Money Follow, Reputation Gate, Cluster Sniper…).
    /// Žádný předem existující DecisionLog se nepředpokládá — implementace si ho v případě potřeby
    /// vytvoří pro audit trail. Latency timestampy ze signálu se prokopírují do PositionEntity.
    /// </summary>
    Task<PositionEntity?> BuyFromSignalAsync(TokenSignal signal, decimal investedSol, CancellationToken ct = default);

    /// <summary>Sell percentage (0-100) of open position. Updates RealizedPnL.</summary>
    Task SellAsync(PositionEntity position, decimal percentToSell, string reason, CancellationToken ct = default);
}
