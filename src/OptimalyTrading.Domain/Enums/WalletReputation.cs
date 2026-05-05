namespace OptimalyTrading.Domain.Enums;

/// <summary>
/// Composite reputation klasifikace walletu — actionable signál pro detection scoring.
/// Auto-derivován ze složek: PerformanceScore + cluster context + funder edges + dev history.
/// Manuální override (TODO future): user může nastavit Following / Blocked přes wallet detail.
/// </summary>
public enum WalletReputation
{
    /// <summary>Žádný silný signál — neutral, žádný score effect.</summary>
    Unknown = 0,

    /// <summary>Trusted: perf ≥50 NEBO 3+ winning tokens v co-buyer clusteru NEBO successful dev.
    /// Token kde 3+ Trusted nakoupili → score bonus +15.</summary>
    Trusted = 1,

    /// <summary>Risky: sniper bot pattern (5+ burst windows) NEBO low perf v low-quality clusteru.
    /// UI varování, žádný score effect (snipers jsou často součást detection signálu).</summary>
    Risky = 2,

    /// <summary>Blacklisted: confirmed serial rugger NEBO rug ring member NEBO known dev sub-wallet.
    /// Token kde 3+ Blacklisted nakoupili → instant penalty -20.</summary>
    Blacklisted = 3
}
