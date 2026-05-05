using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Execution;

/// <summary>
/// Phase 8.5 PumpPortal Lightning real executor — REPLACES DryRun když je Enabled=true.
///
/// Protokol: HTTP POST na <see cref="LightningExecutionOptions.ApiUrl"/> s body { action, mint,
/// amount, denominatedInSol, slippage, priorityFee, pool }. Response { signature } na success.
///
/// HARD SAFETY:
///  - MaxBuySolPerTrade cap (default 0.05 SOL ~$7.50 — odhalí runaway scenarios)
///  - MaxOpenRealPositions cap (default 10 — bankroll guard)
///  - MinSignalConfidence cap (default 80 — slabší signály jdou jen DryRun cestou)
///  - Pokud guard fail nebo HTTP fail → position se NEVYTVOŘÍ (no orphan rows).
/// </summary>
public sealed class LightningExecutionService : IExecutionService
{
    private const decimal SolPriceUsd = 150m;

    private readonly HttpClient _http;
    private readonly IPositionRepository _positionRepo;
    private readonly LightningExecutionOptions _options;
    private readonly ILogger<LightningExecutionService> _logger;

    public LightningExecutionService(
        HttpClient http,
        IPositionRepository positionRepo,
        IOptions<LightningExecutionOptions> options,
        ILogger<LightningExecutionService> logger)
    {
        _http = http;
        _positionRepo = positionRepo;
        _options = options.Value;
        _logger = logger;
        _http.Timeout = TimeSpan.FromSeconds(_options.HttpTimeoutSeconds);
    }

    public int ExecutionMode => (int)Domain.Enums.ExecutionMode.Real;

    public async Task<PositionEntity?> BuyAsync(DecisionLogEntity decision, decimal investedSol, CancellationToken ct = default)
    {
        if (await ShouldRefuseBuyAsync(decision.Mint, investedSol, confidence: 100, ct)) return null;

        var existing = await _positionRepo.GetByMintAsync(decision.Mint, ct);
        if (existing != null) return existing;

        var clamped = ClampInvestedSol(investedSol);
        var (signature, success) = await ExecuteBuyAsync(decision.Mint, clamped, ct);
        if (!success) return null;

        var pos = new PositionEntity
        {
            Mint = decision.Mint,
            Symbol = decision.Symbol,
            DecisionLogId = decision.Id,
            EntryAtUtc = DateTime.UtcNow,
            EntryMarketCapSol = decision.MarketCapSolAtDecision,
            CurrentMarketCapSol = decision.MarketCapSolAtDecision,
            PeakMarketCapSol = decision.MarketCapSolAtDecision,
            InvestedSol = clamped,
            InvestedUsd = clamped * SolPriceUsd,
            ExecutionMode = ExecutionMode,
            Status = (int)PositionStatus.Open,
            StrategyName = "score",
            DetectedAtUtc = decision.DetectedAtUtc,
            DecisionAtUtc = decision.DecidedAtUtc,
            BuyExecutedAtUtc = DateTime.UtcNow,
            Notes = $"sig={signature}"
        };
        await _positionRepo.AddAsync(pos, ct);
        return pos;
    }

    public async Task<PositionEntity?> BuyFromSignalAsync(TokenSignal signal, decimal investedSol, CancellationToken ct = default)
    {
        if (signal.Confidence < _options.MinSignalConfidence)
        {
            _logger.LogInformation("Lightning BUY skip — confidence {Conf} < min {Min} (mint={Mint} strategy={Strategy})",
                signal.Confidence, _options.MinSignalConfidence, signal.Mint, signal.StrategyName);
            return null;
        }
        if (await ShouldRefuseBuyAsync(signal.Mint, investedSol, signal.Confidence, ct)) return null;

        var existing = await _positionRepo.GetByMintAsync(signal.Mint, ct);
        if (existing != null) return existing;

        var clamped = ClampInvestedSol(investedSol);
        var entryMc = signal.MarketCapSolAtSignal;
        if (entryMc <= 0) return null;

        var (signature, success) = await ExecuteBuyAsync(signal.Mint, clamped, ct);
        if (!success) return null;

        var pos = new PositionEntity
        {
            Mint = signal.Mint,
            Symbol = signal.Symbol,
            DecisionLogId = signal.DecisionLogId,
            EntryAtUtc = signal.DecisionAtUtc,
            EntryMarketCapSol = entryMc,
            CurrentMarketCapSol = entryMc,
            PeakMarketCapSol = entryMc,
            InvestedSol = clamped,
            InvestedUsd = clamped * SolPriceUsd,
            ExecutionMode = ExecutionMode,
            Status = (int)PositionStatus.Open,
            StrategyName = signal.StrategyName,
            DetectedAtUtc = signal.DetectedAtUtc,
            DecisionAtUtc = signal.DecisionAtUtc,
            BuyExecutedAtUtc = DateTime.UtcNow,
            Notes = $"sig={signature}; {signal.Reason}"
        };
        await _positionRepo.AddAsync(pos, ct);
        return pos;
    }

    public async Task SellAsync(PositionEntity position, decimal percentToSell, string reason, CancellationToken ct = default)
    {
        if (position.Status != (int)PositionStatus.Open) return;
        if (percentToSell <= 0) return;

        // Lightning SELL request — neumíme přímo procentem, převedeme na SOL hodnotu pozice.
        // Note: PumpPortal API umí denominatedInSol="false" + amount v tokens, ale my držíme jen
        // SOL invested → fallback na "100%" enum hodnotu kterou Pump portal podporuje.
        var sellSpec = percentToSell >= 99.5m ? "100%" : $"{(int)percentToSell}%";
        var (signature, success) = await ExecuteSellAsync(position.Mint, sellSpec, ct);
        if (!success)
        {
            _logger.LogError("Lightning SELL failed pos={Id} mint={Mint} reason={Reason}", position.Id, position.Mint, reason);
            return;
        }

        var multi = position.EntryMarketCapSol > 0
            ? position.CurrentMarketCapSol / position.EntryMarketCapSol
            : 1m;
        var portionSol = position.InvestedSol * Math.Min(1m, percentToSell / 100m);
        var pnlPortionSol = portionSol * (multi - 1m);

        position.RealizedPnLSol += pnlPortionSol;
        position.RealizedPnLUsd = position.RealizedPnLSol * SolPriceUsd;

        if (position.TakeProfit3Hit || position.StopLossHit)
        {
            position.Status = (int)PositionStatus.Closed;
            position.ClosedAtUtc = DateTime.UtcNow;
        }

        var note = $"sell sig={signature}; {reason}";
        position.Notes = string.IsNullOrEmpty(position.Notes) ? note : position.Notes + "; " + note;
        await _positionRepo.UpdateAsync(position, ct);

        _logger.LogInformation("Lightning SELL {Pct}% mint={Mint} multi={Multi:0.00}× pnl={Pnl:+0.0000;-0.0000} SOL ({Reason}) sig={Sig}",
            percentToSell, position.Mint, multi, pnlPortionSol, reason, signature);
    }

    private async Task<bool> ShouldRefuseBuyAsync(string mint, decimal investedSol, int confidence, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(_options.ApiKey))
        {
            _logger.LogError("Lightning BUY refused — ApiKey not configured (mint={Mint})", mint);
            return true;
        }
        if (investedSol > _options.MaxBuySolPerTrade)
        {
            _logger.LogWarning("Lightning BUY refused — investedSol {Sol} > MaxBuySolPerTrade {Max} (mint={Mint})",
                investedSol, _options.MaxBuySolPerTrade, mint);
            return true;
        }

        var openCount = (await _positionRepo.GetOpenAsync(ct)).Count;
        if (openCount >= _options.MaxOpenRealPositions)
        {
            _logger.LogWarning("Lightning BUY refused — open positions {Open} ≥ max {Max} (mint={Mint})",
                openCount, _options.MaxOpenRealPositions, mint);
            return true;
        }
        return false;
    }

    private decimal ClampInvestedSol(decimal investedSol) =>
        Math.Min(investedSol, _options.MaxBuySolPerTrade);

    private async Task<(string Signature, bool Success)> ExecuteBuyAsync(string mint, decimal amountSol, CancellationToken ct)
    {
        var payload = new LightningRequest
        {
            Action = "buy",
            Mint = mint,
            Amount = amountSol,
            DenominatedInSol = "true",
            Slippage = _options.SlippagePct,
            PriorityFee = _options.PriorityFeeSol,
            Pool = _options.Pool
        };
        return await SendAsync(payload, ct);
    }

    private async Task<(string Signature, bool Success)> ExecuteSellAsync(string mint, string amountSpec, CancellationToken ct)
    {
        var payload = new LightningRequest
        {
            Action = "sell",
            Mint = mint,
            Amount = 0,
            AmountString = amountSpec, // "100%" / "50%" / atd.
            DenominatedInSol = "false",
            Slippage = _options.SlippagePct,
            PriorityFee = _options.PriorityFeeSol,
            Pool = _options.Pool
        };
        return await SendAsync(payload, ct);
    }

    private async Task<(string Signature, bool Success)> SendAsync(LightningRequest payload, CancellationToken ct)
    {
        var url = $"{_options.ApiUrl}?api-key={_options.ApiKey}";
        try
        {
            var response = await _http.PostAsJsonAsync(url, payload, ct);
            var body = await response.Content.ReadAsStringAsync(ct);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Lightning HTTP {Status} for {Action} mint={Mint}: {Body}",
                    (int)response.StatusCode, payload.Action, payload.Mint, body);
                return ("", false);
            }
            var parsed = await response.Content.ReadFromJsonAsync<LightningResponse>(cancellationToken: ct);
            var sig = parsed?.Signature ?? "";
            if (string.IsNullOrEmpty(sig))
            {
                _logger.LogError("Lightning {Action} returned empty signature mint={Mint} body={Body}",
                    payload.Action, payload.Mint, body);
                return ("", false);
            }
            _logger.LogInformation("Lightning {Action} OK mint={Mint} amount={Amount} sig={Sig}",
                payload.Action, payload.Mint, payload.Amount, sig);
            return (sig, true);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Lightning {Action} request failed mint={Mint}", payload.Action, payload.Mint);
            return ("", false);
        }
    }

    private sealed class LightningRequest
    {
        [JsonPropertyName("action")] public string Action { get; set; } = "";
        [JsonPropertyName("mint")] public string Mint { get; set; } = "";
        [JsonPropertyName("amount")] public decimal Amount { get; set; }
        [JsonPropertyName("amountString")] public string? AmountString { get; set; }
        [JsonPropertyName("denominatedInSol")] public string DenominatedInSol { get; set; } = "true";
        [JsonPropertyName("slippage")] public int Slippage { get; set; }
        [JsonPropertyName("priorityFee")] public decimal PriorityFee { get; set; }
        [JsonPropertyName("pool")] public string Pool { get; set; } = "auto";
    }

    private sealed class LightningResponse
    {
        [JsonPropertyName("signature")] public string? Signature { get; set; }
    }
}
