namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// V3 Holders check — score 0-10 distribuce držitelů tokenu.
/// Agreguje top 20 holders ze Solana RPC, identifikuje dev wallet + bonding curve PDA,
/// počítá top 10 koncentraci, dev holding %, BC hold %, single whale risk.
/// </summary>
public sealed class V3HoldersCheckEntity
{
    public long Id { get; set; }

    /// <summary>Token mint pro který se V3 počítal.</summary>
    public string Mint { get; set; } = "";

    /// <summary>Dev wallet (z PumpPortal create eventu, pro identifikaci dev v top 20).</summary>
    public string DevWallet { get; set; } = "";

    /// <summary>Čas dokončení V3 checku (UTC). Partition column pro budoucí hypertable.</summary>
    public DateTime CheckedAtUtc { get; set; }

    /// <summary>% supply držený top 10 holders (mimo bonding curve).</summary>
    public decimal Top10ConcentrationPct { get; set; }

    /// <summary>% supply držený dev walletem.</summary>
    public decimal DevHoldingPct { get; set; }

    /// <summary>% supply držený bonding curve PDA (Pump.fun unmigrated portion).</summary>
    public decimal BondingCurvePct { get; set; }

    /// <summary>% supply držený top 1 holder mimo dev a bonding curve (single whale risk).</summary>
    public decimal TopHolderPct { get; set; }

    /// <summary>Kolik holders v top response (typicky 20, méně pro fresh tokens).</summary>
    public int HoldersTopN { get; set; }

    /// <summary>Score 0-10 (10 = dobrá distribuce, 0 = high concentration risk).</summary>
    public int Score { get; set; }

    /// <summary>Bitmaska V3FailReason flagů.</summary>
    public int FailReasons { get; set; }

    /// <summary>Volitelná nota pro debugging.</summary>
    public string? Notes { get; set; }

    /// <summary>Doba RPC volání + výpočtu v ms.</summary>
    public int DurationMs { get; set; }
}
