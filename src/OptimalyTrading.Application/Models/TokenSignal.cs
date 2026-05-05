namespace OptimalyTrading.Application.Models;

/// <summary>
/// Signál ze strategie směrem k execution layer. Reprezentuje "tato strategy doporučuje BUY tohoto mintu".
///
/// Phase 8.1 foundation: emitují strategie (Smart Money Follow, Reputation Gate, Cluster Sniper, Score…),
/// konzumuje StrategySignalConsumerWorker → IExecutionService.BuyFromSignalAsync.
///
/// DetectedAtUtc / DecisionAtUtc se prokopírují do PositionEntity pro latency tracking.
/// </summary>
public sealed record TokenSignal
{
    /// <summary>Token mint (Solana base58 address).</summary>
    public required string Mint { get; init; }

    /// <summary>Symbol/ticker pro UI a logging.</summary>
    public required string Symbol { get; init; }

    /// <summary>Strategy která signál vyvolala — "smart-follow", "reputation-gate", "cluster", "score".</summary>
    public required string StrategyName { get; init; }

    /// <summary>0-100 skóre confidence. Slouží pro tie-breaking pokud víc strategií emituje stejný mint.</summary>
    public required int Confidence { get; init; }

    /// <summary>Kdy strategy poprvé spatřila událost vedoucí k signálu (WS msg, score crossover…).</summary>
    public required DateTime DetectedAtUtc { get; init; }

    /// <summary>Kdy se strategy rozhodla emitovat signál (po vyhodnocení podmínek).</summary>
    public required DateTime DecisionAtUtc { get; init; }

    /// <summary>Volitelný odkaz na existující DecisionLog (pro score strategy, kde už log existuje).</summary>
    public long? DecisionLogId { get; init; }

    /// <summary>MarketCap SOL v moment signálu — entry MC pro pozici.</summary>
    public decimal MarketCapSolAtSignal { get; init; }

    /// <summary>Volitelný human-readable důvod ("smart wallets buying: ABC, DEF" / "trusted creator: XYZ").</summary>
    public string? Reason { get; init; }
}
