namespace OptimalyTrading.Domain.Entities;

/// <summary>
/// V1 Bezpečnostní check — výsledek Solana RPC kontroly nově detekovaného tokenu.
/// Zachytí se mint authority, freeze authority, validní bonding curve a celkové passed/failed.
/// </summary>
public sealed class V1SecurityCheckEntity
{
    public long Id { get; set; }

    /// <summary>Token mint address (base58, 44 znaků).</summary>
    public string Mint { get; set; } = "";

    /// <summary>Bonding curve PDA (z PumpPortal create eventu).</summary>
    public string BondingCurveKey { get; set; } = "";

    /// <summary>Čas dokončení checku (UTC). Partition column pro budoucí hypertable.</summary>
    public DateTime CheckedAtUtc { get; set; }

    /// <summary>Mint authority disabled = nikdo nemůže donatisknout supply (good for memecoin).</summary>
    public bool MintAuthorityDisabled { get; set; }

    /// <summary>Freeze authority disabled = nikdo nemůže zmrazit holders (anti-honeypot).</summary>
    public bool FreezeAuthorityDisabled { get; set; }

    /// <summary>Bonding curve account existuje a obsahuje očekávaná data.</summary>
    public bool BondingCurveOk { get; set; }

    /// <summary>true = všechna 3 kritéria OK = token prochází V1 filtrem.</summary>
    public bool PassedV1 { get; set; }

    /// <summary>Volitelná nota (např. proč failed).</summary>
    public string? Notes { get; set; }

    /// <summary>Doba RPC volání v ms (pro monitoring rychlosti checku).</summary>
    public int DurationMs { get; set; }

    /// <summary>Bitmaska V1FailReason flagů — proč FAIL (může být víc důvodů zároveň).</summary>
    public int FailReasons { get; set; }

    /// <summary>true = mint je Token-2022 program (potenciální honeypot kvůli transfer hooks).</summary>
    public bool IsToken2022 { get; set; }
}
