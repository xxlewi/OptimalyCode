namespace OptimalyTrading.Domain.Enums;

/// <summary>
/// Důvody proč V1 check selhal. Flags = může být víc důvodů zároveň.
/// Pomáhá s analytikou: "z X failů kolik kvůli RPC vs reálně rizikový token?".
///
/// Forward-compat poznámka:
/// - Token-2022 specifikace má 30+ extension typů. Detekujeme jen subset (TransferHook,
///   PermanentDelegate, TransferFeeConfig, MintCloseAuthority, DefaultAccountStateFrozen,
///   NonTransferable, ConfidentialTransferMint).
/// - Neznáme extension typy se logují přes ILogger.LogWarning + Notes — analyzovat a přidat
///   detekci pokud Pump.fun začne používat (např. Group/Member pointers).
/// - Nový flag = bumknout SchemaVersion, dodat migraci pro re-parse historických řádků.
/// </summary>
[Flags]
public enum V1FailReason
{
    None = 0,

    /// <summary>RPC nevrátilo data (Result.Value=null) — node lag nebo neexistuje yet.</summary>
    MintRpcUnavailable = 1 << 0,

    /// <summary>Mint account data má neočekávaný layout (cizí program).</summary>
    MintLayoutInvalid = 1 << 1,

    /// <summary>Mint authority je stále aktivní = dev může donatisknout supply.</summary>
    MintAuthorityActive = 1 << 2,

    /// <summary>Freeze authority je stále aktivní = dev může zmrazit holders (honeypot risk).</summary>
    FreezeAuthorityActive = 1 << 3,

    /// <summary>Bonding curve PDA RPC nedostupné.</summary>
    BondingCurveRpcUnavailable = 1 << 4,

    /// <summary>Bonding curve PDA má neočekávaná data.</summary>
    BondingCurveInvalid = 1 << 5,

    /// <summary>Bonding curve už migrovala (complete=true) — token už není na Pump.fun.</summary>
    BondingCurveComplete = 1 << 6,

    /// <summary>Token-2022 program — Pump.fun default. Informativní, ne hard FAIL.</summary>
    Token2022Detected = 1 << 7,

    /// <summary>Exception během RPC volání.</summary>
    Exception = 1 << 8,

    /// <summary>Token-2022 má TransferHook extension — může blokovat sells (honeypot).</summary>
    TransferHookActive = 1 << 9,

    /// <summary>Token-2022 má PermanentDelegate — owner může převést cizí tokeny.</summary>
    PermanentDelegateActive = 1 << 10,

    /// <summary>Token-2022 má TransferFeeConfig — skrytý sell tax (dev vybírá z každého převodu).</summary>
    TransferFeeActive = 1 << 11,

    /// <summary>Token-2022 má MintCloseAuthority — owner může zavřít mint účet (rugpull).</summary>
    MintCloseAuthorityActive = 1 << 12,

    /// <summary>Token-2022 má DefaultAccountState=Frozen — nové accounty startují frozen.</summary>
    DefaultFrozenStateActive = 1 << 13,

    /// <summary>Token-2022 má NonTransferable — token vůbec nelze převést (extreme honeypot).</summary>
    NonTransferableActive = 1 << 14,

    /// <summary>Token-2022 má ConfidentialTransferMint — komplikuje sells, neobvyklé pro Pump.fun.</summary>
    ConfidentialTransferActive = 1 << 15,

    /// <summary>V1 fronta channel přetékala (DropOldest fallback) — chyběla data.</summary>
    QueueOverflow = 1 << 16
}
