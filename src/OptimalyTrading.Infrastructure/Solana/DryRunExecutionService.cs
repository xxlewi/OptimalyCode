using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Execution;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// DRY-RUN executor — vytvoří PositionEntity v DB, žádný reálný trade.
/// Slouží pro validation: "kdybychom byli v Dec 5 koupili tuhle 50× rocketovou MEMU?"
/// PositionUpdater pak sleduje token_trades a hodnotí take-profit/stop-loss outcomes.
///
/// Hard-coded SOL price = 150 USD (cena se v dev stačí). V production napojit na pricing oracle.
/// </summary>
public sealed class DryRunExecutionService : IExecutionService
{
    private const decimal SolPriceUsd = 150m;

    private readonly IPositionRepository _positionRepo;
    private readonly DryRunExecutionOptions _options;
    private readonly ILogger<DryRunExecutionService> _logger;

    public DryRunExecutionService(
        IPositionRepository positionRepo,
        IOptions<DryRunExecutionOptions> options,
        ILogger<DryRunExecutionService> logger)
    {
        _positionRepo = positionRepo;
        _options = options.Value;
        _logger = logger;
    }

    public int ExecutionMode => (int)Domain.Enums.ExecutionMode.DryRun;

    /// <summary>
    /// Phase 8.7 guard — refuse pokud bankroll cap dosažen, invested příliš velký, nebo
    /// (pro signal-based) confidence pod threshold. Symmetrický s LightningExecutionService.
    /// </summary>
    private async Task<bool> ShouldRefuseBuyAsync(string mint, decimal investedSol, int confidence, CancellationToken ct)
    {
        if (investedSol > _options.MaxBuySolPerTrade)
        {
            _logger.LogWarning("DryRun BUY refused — investedSol {Sol} > MaxBuySolPerTrade {Max} (mint={Mint})",
                investedSol, _options.MaxBuySolPerTrade, mint);
            return true;
        }
        if (confidence < _options.MinSignalConfidence)
        {
            _logger.LogInformation("DryRun BUY refused — confidence {Conf} < min {Min} (mint={Mint})",
                confidence, _options.MinSignalConfidence, mint);
            return true;
        }
        var openCount = await _positionRepo.CountOpenAsync(ct);
        if (openCount >= _options.MaxOpenPositions)
        {
            _logger.LogWarning("DryRun BUY refused — open positions {Open} ≥ MaxOpenPositions {Max} (mint={Mint})",
                openCount, _options.MaxOpenPositions, mint);
            return true;
        }
        return false;
    }

    private decimal ClampInvestedSol(decimal investedSol) =>
        Math.Min(investedSol, _options.MaxBuySolPerTrade);

    public async Task<PositionEntity?> BuyAsync(DecisionLogEntity decision, decimal investedSol, CancellationToken ct = default)
    {
        // Idempotence — 1 pozice per mint.
        var existing = await _positionRepo.GetByMintAsync(decision.Mint, ct);
        if (existing != null)
        {
            _logger.LogDebug("DryRun BUY skip — position pro mint {Mint} už existuje (id={Id})", decision.Mint, existing.Id);
            return existing;
        }

        // Phase 8.7 guards — symmetric s Lightning. Score path má confidence 100 (full trust legacy ladder).
        if (await ShouldRefuseBuyAsync(decision.Mint, investedSol, confidence: 100, ct)) return null;
        var clampedSol = ClampInvestedSol(investedSol);

        var entryMc = decision.MarketCapSolAtDecision;
        if (entryMc <= 0)
        {
            _logger.LogWarning("DryRun BUY skip — entry MC=0 pro mint {Mint}", decision.Mint);
            return null;
        }

        // EntryAtUtc = decision time (ne now) — kritické pro retroaktivní backfill backtest:
        // worker pak správně spočítá held_duration a může time-exitovat staré pozice.
        // Pro live AutoBuy (decision z poslední 2h) je rozdíl zanedbatelný.
        var pos = new PositionEntity
        {
            Mint = decision.Mint,
            Symbol = decision.Symbol,
            DecisionLogId = decision.Id,
            EntryAtUtc = decision.DecidedAtUtc,
            EntryMarketCapSol = entryMc,
            CurrentMarketCapSol = entryMc,
            PeakMarketCapSol = entryMc,
            InvestedSol = clampedSol,
            InvestedUsd = clampedSol * SolPriceUsd,
            ExecutionMode = ExecutionMode,
            Status = (int)PositionStatus.Open,
            // Phase 8.1: latency tracking — score path používá DecisionLog timestampy.
            StrategyName = "score",
            DetectedAtUtc = decision.DetectedAtUtc,
            DecisionAtUtc = decision.DecidedAtUtc,
            BuyExecutedAtUtc = DateTime.UtcNow
        };
        await _positionRepo.AddAsync(pos, ct);

        _logger.LogInformation("DryRun BUY {Sol} SOL ({Usd:F2} USD) mint={Mint} entryMC={Mc} score={Score}",
            clampedSol, pos.InvestedUsd, decision.Mint, entryMc, decision.FinalScore);
        return pos;
    }

    public async Task<PositionEntity?> BuyFromSignalAsync(TokenSignal signal, decimal investedSol, CancellationToken ct = default)
    {
        // Idempotence — 1 pozice per mint, ať už strategy nebo legacy score.
        var existing = await _positionRepo.GetByMintAsync(signal.Mint, ct);
        if (existing != null)
        {
            _logger.LogDebug("DryRun BUY (signal) skip — position pro mint {Mint} už existuje (id={Id}, prev strategy={Prev})",
                signal.Mint, existing.Id, existing.StrategyName);
            return existing;
        }

        // Phase 8.7 guards — refuse pokud cap dosažen, signal slabý, nebo invested too big.
        if (await ShouldRefuseBuyAsync(signal.Mint, investedSol, signal.Confidence, ct)) return null;
        var clampedSol = ClampInvestedSol(investedSol);

        var entryMc = signal.MarketCapSolAtSignal;
        if (entryMc <= 0)
        {
            _logger.LogWarning("DryRun BUY (signal) skip — entry MC=0 pro mint {Mint} strategy={Strategy}",
                signal.Mint, signal.StrategyName);
            return null;
        }

        var pos = new PositionEntity
        {
            Mint = signal.Mint,
            Symbol = signal.Symbol,
            DecisionLogId = signal.DecisionLogId,
            EntryAtUtc = signal.DecisionAtUtc,
            EntryMarketCapSol = entryMc,
            CurrentMarketCapSol = entryMc,
            PeakMarketCapSol = entryMc,
            InvestedSol = clampedSol,
            InvestedUsd = clampedSol * SolPriceUsd,
            ExecutionMode = ExecutionMode,
            Status = (int)PositionStatus.Open,
            StrategyName = signal.StrategyName,
            DetectedAtUtc = signal.DetectedAtUtc,
            DecisionAtUtc = signal.DecisionAtUtc,
            BuyExecutedAtUtc = DateTime.UtcNow,
            Notes = signal.Reason
        };
        await _positionRepo.AddAsync(pos, ct);

        var detectionToBuyMs = (DateTime.UtcNow - signal.DetectedAtUtc).TotalMilliseconds;
        _logger.LogInformation(
            "DryRun BUY (signal) {Sol} SOL ({Usd:F2} USD) mint={Mint} strategy={Strategy} confidence={Conf} entryMC={Mc} latency={Lat:F0}ms",
            clampedSol, pos.InvestedUsd, signal.Mint, signal.StrategyName, signal.Confidence, entryMc, detectionToBuyMs);
        return pos;
    }

    public async Task SellAsync(PositionEntity position, decimal percentToSell, string reason, CancellationToken ct = default)
    {
        if (position.Status != (int)PositionStatus.Open) return;
        if (percentToSell <= 0) return;

        var multi = position.EntryMarketCapSol > 0
            ? position.CurrentMarketCapSol / position.EntryMarketCapSol
            : 1m;

        var portionSol = position.InvestedSol * Math.Min(1m, percentToSell / 100m);
        var pnlPortionSol = portionSol * (multi - 1m);

        position.RealizedPnLSol += pnlPortionSol;
        position.RealizedPnLUsd = position.RealizedPnLSol * SolPriceUsd;

        // Final exits: TP3 (full ladder), SL nebo time-exit (oba se markují StopLossHit=true)
        // → pozice se zavírá. TP1/TP2 jen sníží zbývající podíl, pozice zůstává Open.
        if (position.TakeProfit3Hit || position.StopLossHit)
        {
            position.Status = (int)PositionStatus.Closed;
            position.ClosedAtUtc = DateTime.UtcNow;
        }

        position.Notes = string.IsNullOrEmpty(position.Notes)
            ? reason
            : position.Notes + "; " + reason;

        await _positionRepo.UpdateAsync(position, ct);

        _logger.LogInformation("DryRun SELL {Pct}% mint={Mint} multi={Multi:0.00}× pnl={Pnl:+0.0000;-0.0000} SOL ({Reason})",
            percentToSell, position.Mint, multi, pnlPortionSol, reason);
    }
}
