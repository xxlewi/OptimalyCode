namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Pozice — buy/sell simulace nebo real trade. V dev fázi pouze DRY-RUN
/// (no actual SOL movement, jen logování trajektorie pro backtesting).
///
/// Lifecycle:
///  - Created: ExecutionWorker po novém StrongBuy/Buy decision → BUY v DryRun, Status=Open
///  - Updated: PositionUpdater periodicky přepočítá CurrentMc, hits take-profit/stop-loss
///  - Closed: po posledním sell (TP3 nebo SL) → Status=Closed, RealizedPnLSol finalizován
/// </summary>
public sealed class PositionEntity
{
    public long Id { get; set; }

    /// <summary>Token mint.</summary>
    public string Mint { get; set; } = "";

    /// <summary>Symbol pro UI.</summary>
    public string Symbol { get; set; } = "";

    /// <summary>FK na decision_logs (mint je unique). Null = manual buy bez decision.</summary>
    public long? DecisionLogId { get; set; }

    /// <summary>Čas otevření pozice (BUY).</summary>
    public DateTime EntryAtUtc { get; set; }

    /// <summary>MarketCap SOL v moment BUY.</summary>
    public decimal EntryMarketCapSol { get; set; }

    /// <summary>Invested SOL (default 0.05 dev, podle BankrollSettings v production).</summary>
    public decimal InvestedSol { get; set; }

    /// <summary>USD ekvivalent z hardcoded SOL price (dev default 150).</summary>
    public decimal InvestedUsd { get; set; }

    /// <summary>Aktuální MarketCap SOL (per latest token_trade).</summary>
    public decimal CurrentMarketCapSol { get; set; }

    /// <summary>Peak MarketCap SOL od BUY (pro running max multiplier).</summary>
    public decimal PeakMarketCapSol { get; set; }

    /// <summary>Take-profit ladder hits (per docs: 5×, 10×, 50×).</summary>
    public bool TakeProfit1Hit { get; set; }
    public bool TakeProfit2Hit { get; set; }
    public bool TakeProfit3Hit { get; set; }

    /// <summary>Stop-loss -50% hit.</summary>
    public bool StopLossHit { get; set; }

    /// <summary>Realized PnL SOL — sumarka částečných sellů (TP1 50%, TP2 25%, TP3 25%, nebo SL 100%).</summary>
    public decimal RealizedPnLSol { get; set; }

    /// <summary>USD ekvivalent.</summary>
    public decimal RealizedPnLUsd { get; set; }

    /// <summary>Pokud uzavřena, čas closure. Null = stále open.</summary>
    public DateTime? ClosedAtUtc { get; set; }

    /// <summary>0=DryRun, 1=Real (PumpPortal Lightning), 2=Manual.</summary>
    public int ExecutionMode { get; set; }

    /// <summary>Status: 0=Open, 1=Closed, 2=Failed (real trade error).</summary>
    public int Status { get; set; }

    /// <summary>Volitelná notes (důvod uzavření, error).</summary>
    public string? Notes { get; set; }

    // === Phase 8.1 latency tracking ===
    // Účel: měřit latence pipeline (detection → decision → execution) per strategy.
    // Smart Money Follow / Cluster Sniper potřebují sub-minutovou execution → bez měření
    // nepoznáme, jestli edge zachycujeme včas.

    /// <summary>Strategy která vyvolala buy (Phase 8.1+). "score" = legacy V1-V6 + DecisionLog path.</summary>
    public string StrategyName { get; set; } = "score";

    /// <summary>Kdy strategy poprvé detekovala signál (např. WS event, smart wallet swap).</summary>
    public DateTime? DetectedAtUtc { get; set; }

    /// <summary>Kdy strategy emitovala TokenSignal (rozhodla se BUY).</summary>
    public DateTime? DecisionAtUtc { get; set; }

    /// <summary>Kdy reálně proběhl BUY (DryRun = persist do DB, Real = mempool confirmed).</summary>
    public DateTime? BuyExecutedAtUtc { get; set; }
}
