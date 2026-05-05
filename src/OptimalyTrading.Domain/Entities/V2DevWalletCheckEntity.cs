namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// V2 Dev Wallet check — score 0-10 dev walletu (traderPublicKey z PumpPortal eventu).
/// Agreguje: lifetime token count (Solana RPC signatures), 24h burst (naše DB),
/// wallet age, SOL balance.
/// </summary>
public sealed class V2DevWalletCheckEntity
{
    public long Id { get; set; }

    /// <summary>Token mint pro který se V2 počítal.</summary>
    public string Mint { get; set; } = "";

    /// <summary>Dev wallet (traderPublicKey z create eventu).</summary>
    public string DevWallet { get; set; } = "";

    /// <summary>Čas dokončení V2 checku (UTC). Partition column pro budoucí hypertable.</summary>
    public DateTime CheckedAtUtc { get; set; }

    /// <summary>Lifetime tx count z getSignaturesForAddress (max 1000).</summary>
    public int TotalTokensCount { get; set; }

    /// <summary>Tokeny od stejného devu za posledních 24h v naší DB.</summary>
    public int RecentTokensCount { get; set; }

    /// <summary>Stáří walletu ve dnech (od první TX).</summary>
    public int WalletAgeDays { get; set; }

    /// <summary>SOL balance walletu v jednotkách SOL (ne lamports).</summary>
    public decimal SolBalance { get; set; }

    /// <summary>Score 0-10 (10 = bezpečný experienced dev, 0 = serial rugger).</summary>
    public int Score { get; set; }

    /// <summary>Bitmaska V2FailReason flagů — proč penalty (může být víc důvodů).</summary>
    public int FailReasons { get; set; }

    /// <summary>Volitelná nota pro debugging.</summary>
    public string? Notes { get; set; }

    /// <summary>Doba RPC volání + výpočtu v ms.</summary>
    public int DurationMs { get; set; }

    /// <summary>Phase D: Avg peak multiplier dev past tokens (z V4 outcomes). 0 = no past data.</summary>
    public decimal DevAvgPeakMultiplier { get; set; }

    /// <summary>Phase D: Pump count z dev past tokens (V4 OutcomeStatus1h = 1).</summary>
    public int DevPastPumpCount { get; set; }

    /// <summary>Phase D: Total past tokens by tento dev (distinct mints).</summary>
    public int DevPastTokensCount { get; set; }
}
