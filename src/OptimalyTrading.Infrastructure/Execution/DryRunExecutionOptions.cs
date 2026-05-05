namespace OptimalyTrading.Infrastructure.Execution;

/// <summary>
/// Phase 8.7 — symmetrické guards pro DryRunExecutionService analogicky k LightningExecutionOptions.
/// Bind v "Execution:DryRun". Důvod: simulace musí reflektovat real money behavior, jinak DryRun
/// statistiky lžou (např. 100+ open positions kdy Lightning by refused after 10).
///
/// Defaults jsou shodné s LightningExecutionOptions — pokud user override Lightning, měl by
/// ručně upravit i DryRun aby simulace odpovídala plánu.
/// </summary>
public sealed class DryRunExecutionOptions
{
    public const string SectionName = "Execution:DryRun";

    /// <summary>Max SOL per single BUY trade. Default 0.05.</summary>
    public decimal MaxBuySolPerTrade { get; set; } = 0.05m;

    /// <summary>Max počet otevřených pozic současně. Default 10 — bankroll cap.</summary>
    public int MaxOpenPositions { get; set; } = 10;

    /// <summary>Min Confidence pro signal-based BUY (BuyFromSignalAsync). Default 0 (legacy DryRun beze změny).</summary>
    public int MinSignalConfidence { get; set; } = 0;
}
