namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Raw PumpPortal "create" event — nový token na Pump.fun.
/// Append-only, hypertable v TimescaleDB partitionovaná podle ReceivedAtUtc.
/// </summary>
public sealed class PumpPortalCreateEventEntity
{
    public long Id { get; set; }

    /// <summary>Čas přijetí zprávy (UTC). Partitioning key.</summary>
    public DateTime ReceivedAtUtc { get; set; }

    /// <summary>Solana TX signature (base58, ~88 znaků).</summary>
    public string Signature { get; set; } = "";

    /// <summary>Token mint address (base58, 44 znaků). Primární business klíč.</summary>
    public string Mint { get; set; } = "";

    /// <summary>Dev wallet — kdo token vytvořil.</summary>
    public string TraderPublicKey { get; set; } = "";

    /// <summary>"create" nebo jiný typ.</summary>
    public string TxType { get; set; } = "";

    /// <summary>Kolik tokenů dev získal v create TX.</summary>
    public decimal InitialBuy { get; set; }

    /// <summary>Kolik SOL dev vložil v create TX. 0.5 SOL = default Pump.fun seed.</summary>
    public decimal SolAmount { get; set; }

    /// <summary>PDA bonding curve účtu (kontrola LP locked).</summary>
    public string BondingCurveKey { get; set; } = "";

    /// <summary>Virtual tokens v bonding curve při create.</summary>
    public decimal VTokensInBondingCurve { get; set; }

    /// <summary>Virtual SOL v bonding curve při create (~30 SOL standard).</summary>
    public decimal VSolInBondingCurve { get; set; }

    /// <summary>Počáteční market cap v SOL.</summary>
    public decimal MarketCapSol { get; set; }

    /// <summary>Token name (z metadata).</summary>
    public string Name { get; set; } = "";

    /// <summary>Token symbol.</summary>
    public string Symbol { get; set; } = "";

    /// <summary>IPFS URI metadata (image, description, social links).</summary>
    public string Uri { get; set; } = "";

    /// <summary>Pump.fun feature flag.</summary>
    public bool IsMayhemMode { get; set; }

    /// <summary>"pump" = Pump.fun bonding curve.</summary>
    public string Pool { get; set; } = "";

    /// <summary>Plný JSON pro retroaktivní reparsování když Pump.fun přidá pole.</summary>
    public string RawJson { get; set; } = "";

    /// <summary>
    /// Verze parsovaného schématu. 1 = počáteční layout (mint, traderPublicKey, initialBuy, ...).
    /// Pokud Pump.fun změní pole, zvedneme verzi a re-parsujeme RawJson.
    /// </summary>
    public int SchemaVersion { get; set; } = 1;
}
