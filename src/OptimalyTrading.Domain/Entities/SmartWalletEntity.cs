using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// Známý "smart money" wallet — KOL, whale, sniper, dev.
/// Seedované z research / on-chain analytics. Časem se updatuje
/// (přidávat self-derived z V4 winners — tokeny co pumpedly, kdo je nakoupil first).
/// </summary>
public sealed class SmartWalletEntity
{
    public long Id { get; set; }

    /// <summary>Solana wallet address (base58).</summary>
    public string Address { get; set; } = "";

    /// <summary>Lidské jméno / popis (např. "@cryptoinfluencer", "Whale-001").</summary>
    public string Label { get; set; } = "";

    /// <summary>Kategorie wallet (KOL / Whale / SmartMoney / Sniper / Developer).</summary>
    public int Category { get; set; }

    /// <summary>Volitelný source (ex. "DexScreener trending", "GMGN top traders", "manual research").</summary>
    public string? Source { get; set; }

    /// <summary>Volitelné notes / context.</summary>
    public string? Notes { get; set; }

    /// <summary>true = aktivně sledovaný; false = wallet vyřazen (rugger, dead).</summary>
    public bool IsActive { get; set; } = true;

    public DateTime AddedAtUtc { get; set; }

    public DateTime? LastSeenAtUtc { get; set; }

    /// <summary>Manual override váha pro V5 score (default 0 = použít defaults per category).</summary>
    public int? WeightOverride { get; set; }

    // === Network metrics — recomputed by WalletNetworkBuilder ===

    /// <summary>Total kupů (buy txs) tohoto walletu napříč všemi tokens v naší DB.</summary>
    public int BuyCount { get; set; }

    /// <summary>Win count = kolik kupů skončilo Pump (z V4 outcome). Win rate = WinCount / BuyCount.</summary>
    public int WinCount { get; set; }

    /// <summary>Total tokens vytvořené (jen Developer category z pump_portal_create_events).</summary>
    public int TokensCreatedCount { get; set; }

    /// <summary>Total SOL spent na buys (proxy "size" walletu).</summary>
    public decimal TotalBuySolVolume { get; set; }

    // === Reputation (auto-derived by WalletReputationScorer) ===

    /// <summary>Composite reputation int z WalletReputation enum (0=Unknown, 1=Trusted, 2=Risky, 3=Blacklisted).</summary>
    public int Reputation { get; set; }

    /// <summary>Čitelný důvod proč ta reputace (pro UI tooltip).</summary>
    public string? ReputationReason { get; set; }

    /// <summary>Kdy byla reputace naposled přepočítána.</summary>
    public DateTime? ReputationUpdatedAtUtc { get; set; }
}
