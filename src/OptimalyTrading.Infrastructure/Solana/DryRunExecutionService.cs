using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;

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
    private readonly ILogger<DryRunExecutionService> _logger;

    public DryRunExecutionService(IPositionRepository positionRepo, ILogger<DryRunExecutionService> logger)
    {
        _positionRepo = positionRepo;
        _logger = logger;
    }

    public int ExecutionMode => (int)Domain.Enums.ExecutionMode.DryRun;

    public async Task<PositionEntity?> BuyAsync(DecisionLogEntity decision, decimal investedSol, CancellationToken ct = default)
    {
        // Idempotence — 1 pozice per mint.
        var existing = await _positionRepo.GetByMintAsync(decision.Mint, ct);
        if (existing != null)
        {
            _logger.LogDebug("DryRun BUY skip — position pro mint {Mint} už existuje (id={Id})", decision.Mint, existing.Id);
            return existing;
        }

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
            InvestedSol = investedSol,
            InvestedUsd = investedSol * SolPriceUsd,
            ExecutionMode = ExecutionMode,
            Status = (int)PositionStatus.Open
        };
        await _positionRepo.AddAsync(pos, ct);

        _logger.LogInformation("DryRun BUY {Sol} SOL ({Usd:F2} USD) mint={Mint} entryMC={Mc} score={Score}",
            investedSol, pos.InvestedUsd, decision.Mint, entryMc, decision.FinalScore);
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
