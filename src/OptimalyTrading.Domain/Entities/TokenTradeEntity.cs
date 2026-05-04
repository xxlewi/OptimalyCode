namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Raw trade event z PumpPortal subscribeTokenTrade.
/// Hypertable v TimescaleDB partitioned by ReceivedAtUtc.
/// Source pro V4 velocity continuous aggregates (1m/5m/15m candles).
/// </summary>
public sealed class TokenTradeEntity
{
    public long Id { get; set; }

    /// <summary>Čas přijetí trade (UTC). Partition column pro hypertable.</summary>
    public DateTime ReceivedAtUtc { get; set; }

    /// <summary>Token mint address.</summary>
    public string Mint { get; set; } = "";

    /// <summary>Solana TX signature (unique per slot).</summary>
    public string Signature { get; set; } = "";

    /// <summary>Trader wallet (kdo nakoupil/prodal).</summary>
    public string TraderPublicKey { get; set; } = "";

    /// <summary>"buy" nebo "sell".</summary>
    public string TxType { get; set; } = "";

    /// <summary>Kolik SOL trader zaplatil/dostal.</summary>
    public decimal SolAmount { get; set; }

    /// <summary>Kolik tokenů trader nakoupil/prodal.</summary>
    public decimal TokenAmount { get; set; }

    /// <summary>Trader's nový balance po této TX.</summary>
    public decimal NewTokenBalance { get; set; }

    /// <summary>Bonding curve virtual SOL po TX.</summary>
    public decimal VSolInBondingCurve { get; set; }

    /// <summary>Bonding curve virtual tokens po TX.</summary>
    public decimal VTokensInBondingCurve { get; set; }

    /// <summary>Market cap v SOL po TX.</summary>
    public decimal MarketCapSol { get; set; }

    /// <summary>"pump" = Pump.fun bonding curve.</summary>
    public string Pool { get; set; } = "";

    /// <summary>Plný JSON pro retroaktivní reparsing.</summary>
    public string RawJson { get; set; } = "";

    /// <summary>Verze schema (default 1).</summary>
    public int SchemaVersion { get; set; } = 1;
}
