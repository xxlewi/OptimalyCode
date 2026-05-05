namespace OptimalyTrading.Infrastructure.Execution;

/// <summary>
/// Konfigurace PumpPortal Lightning API real execution (Phase 8.5).
/// Bind v "Execution:Lightning". Default <see cref="Enabled"/>=false — opt-in **explicit**, žádný auto-flip.
///
/// PumpPortal Lightning model:
///  - Uživatel deposituje SOL na PumpPortal-managed wallet (API key linked).
///  - Trade volá HTTP API, signature vrací PumpPortal po confirmation.
///  - Žádný local keypair = žádný leak risk, ale custodial = trust assumption.
/// </summary>
public sealed class LightningExecutionOptions
{
    public const string SectionName = "Execution:Lightning";

    /// <summary>Master switch. Default false. Pokud true + ApiKey set → DI substituuje DryRun za Lightning.</summary>
    public bool Enabled { get; set; } = false;

    /// <summary>PumpPortal Lightning API key. Sourced from PumpPortal account dashboard.</summary>
    public string? ApiKey { get; set; }

    /// <summary>API base URL. Default oficiální PumpPortal.</summary>
    public string ApiUrl { get; set; } = "https://pumpportal.fun/api/trade";

    /// <summary>Slippage tolerance v % (0-100). Default 10 — pump.fun má extreme volatilitu.</summary>
    public int SlippagePct { get; set; } = 10;

    /// <summary>Priority fee v SOL. Default 0.005 = 5M lamports — competitive proti snipers.</summary>
    public decimal PriorityFeeSol { get; set; } = 0.005m;

    /// <summary>Pool: "pump" | "raydium" | "pump-amm" | "auto". Default "auto".</summary>
    public string Pool { get; set; } = "auto";

    // === HARD SAFETY GUARDS — nepřejdou bez explicitního config-u ===

    /// <summary>Max SOL per single BUY trade. Default 0.05 — odhalí edge case kdy by signal vyrobil obrovský trade.</summary>
    public decimal MaxBuySolPerTrade { get; set; } = 0.05m;

    /// <summary>Max počet otevřených real positions současně. Default 10 — bankroll cap.</summary>
    public int MaxOpenRealPositions { get; set; } = 10;

    /// <summary>Vyžaduj že Confidence ≥ N pro real BUY. Default 80 — trusted signaly only.</summary>
    public int MinSignalConfidence { get; set; } = 80;

    /// <summary>HTTP timeout v sekundách. Default 30 — pump.fun execution latency.</summary>
    public int HttpTimeoutSeconds { get; set; } = 30;
}
