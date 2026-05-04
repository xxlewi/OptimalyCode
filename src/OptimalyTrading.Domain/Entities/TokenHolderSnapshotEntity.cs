namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Snapshot top 20 holderů per token v okamžiku V3 checku.
/// Akumuluje detailní data pro pozdější network analysis:
///  - Detect dev sub-wallets (wallets co drží + jsou Developer category)
///  - Detect smart money holders (winners holding token = bullish)
///  - Detect sniper presence (rapid buyer holding = pump-and-dump risk)
///  - Track holder evolution v čase (weakening grip = migration / dump-off)
///
/// Hypertable s retention policy (30 dní) jako token_trades.
/// </summary>
public sealed class TokenHolderSnapshotEntity
{
    public long Id { get; set; }

    /// <summary>Čas snapshot (UTC). Partition column pro hypertable.</summary>
    public DateTime SnapshotAtUtc { get; set; }

    /// <summary>Token mint.</summary>
    public string Mint { get; set; } = "";

    /// <summary>Pořadí v top 20 (1 = největší holder).</summary>
    public int Rank { get; set; }

    /// <summary>Token account address (z getTokenLargestAccounts).</summary>
    public string TokenAccountAddress { get; set; } = "";

    /// <summary>Owner wallet address (z getMultipleAccounts lookup).</summary>
    public string OwnerAddress { get; set; } = "";

    /// <summary>UI amount tokenu (lidsky čitelné množství).</summary>
    public decimal UiAmount { get; set; }

    /// <summary>Procento z total supply (0-100).</summary>
    public decimal PercentOfSupply { get; set; }

    /// <summary>
    /// Kategorie holdera v okamžiku snapshot (lookup do smart_wallets, snapshot value).
    /// 0=Unknown, 1=KOL, 2=Whale, 3=SmartMoney, 4=Sniper, 5=Developer.
    /// </summary>
    public int HolderCategory { get; set; }

    /// <summary>true = tento holder je dev wallet (creator) tokenu.</summary>
    public bool IsDeveloperWallet { get; set; }

    /// <summary>true = tento holder je bonding curve PDA (ne real wallet).</summary>
    public bool IsBondingCurve { get; set; }
}
