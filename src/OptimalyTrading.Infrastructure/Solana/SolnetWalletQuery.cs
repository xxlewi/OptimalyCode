using OptimalyTrading.Application.Interfaces;
using Solnet.Rpc;
using Solnet.Rpc.Models;
using Solnet.Rpc.Types;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Production adapter: ISolanaWalletQuery → Solnet IRpcClient s retry logikou.
/// </summary>
public sealed class SolnetWalletQuery : ISolanaWalletQuery
{
    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(12)
    ];

    private readonly IRpcClient _rpc;

    public SolnetWalletQuery(IRpcClient rpc)
    {
        _rpc = rpc;
    }

    public async Task<IReadOnlyList<WalletSignature>?> GetSignaturesAsync(string address, int limit, CancellationToken ct = default)
    {
        var attempt = await _rpc.GetSignaturesForAddressAsync(address, (ulong)limit, commitment: Commitment.Confirmed);
        // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
        if (attempt.WasSuccessful && attempt.Result != null) return Map(attempt.Result);

        foreach (var delay in RetryDelays)
        {
            try { await Task.Delay(delay, ct); }
            catch (OperationCanceledException) { return null; }

            attempt = await _rpc.GetSignaturesForAddressAsync(address, (ulong)limit, commitment: Commitment.Confirmed);
            // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
            if (attempt.WasSuccessful && attempt.Result != null) return Map(attempt.Result);
        }
        return null;
    }

    public async Task<ulong?> GetBalanceLamportsAsync(string address, CancellationToken ct = default)
    {
        var attempt = await _rpc.GetBalanceAsync(address, Commitment.Confirmed);
        // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
        if (attempt.WasSuccessful && attempt.Result != null) return attempt.Result.Value;

        foreach (var delay in RetryDelays)
        {
            try { await Task.Delay(delay, ct); }
            catch (OperationCanceledException) { return null; }

            attempt = await _rpc.GetBalanceAsync(address, Commitment.Confirmed);
            // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
            if (attempt.WasSuccessful && attempt.Result != null) return attempt.Result.Value;
        }
        return null;
    }

    public async Task<WalletFunderInfo?> GetFunderAsync(string wallet, CancellationToken ct = default)
    {
        // 1) Get signatures (max 1000) — find oldest.
        var sigs = await GetSignaturesAsync(wallet, 1000, ct);
        if (sigs == null || sigs.Count == 0) return null;

        // Oldest signature = chronologically first tx. Solnet vrací newest first → take last.
        var oldest = sigs[^1];
        if (string.IsNullOrEmpty(oldest.Signature)) return null;

        // 2) Get transaction details s pre/post balance changes.
        var txAttempt = await _rpc.GetTransactionAsync(oldest.Signature, Commitment.Confirmed);
        // suppress-ASY001: Solnet RequestResult.Result je property
        if (!txAttempt.WasSuccessful || txAttempt.Result == null) return null;

        var tx = txAttempt.Result;
        var txInfo = tx.Transaction as TransactionInfo;
        var message = txInfo?.Message;
        if (tx.Meta == null || message == null) return null;

        // AccountKeys může být null/empty pokud encoding nestandardní.
        var keysList = message.AccountKeys;
        if (keysList == null) return null;

        // Solnet AccountKeys = string[] (base58 addresses).
        var accountKeys = keysList.ToArray();
        if (accountKeys.Length == 0) return null;
        var preBalances = tx.Meta.PreBalances;
        var postBalances = tx.Meta.PostBalances;
        if (preBalances == null || postBalances == null
            || preBalances.Length != accountKeys.Length
            || postBalances.Length != accountKeys.Length) return null;

        // 3) Find target wallet index.
        int targetIdx = Array.IndexOf(accountKeys, wallet);
        if (targetIdx < 0) return null;

        var targetDelta = (long)postBalances[targetIdx] - (long)preBalances[targetIdx];
        if (targetDelta <= 0) return null;

        // 4) Find sender — largest negative delta.
        int senderIdx = -1;
        long maxNegDelta = 0;
        for (int i = 0; i < accountKeys.Length; i++)
        {
            if (i == targetIdx) continue;
            var delta = (long)postBalances[i] - (long)preBalances[i];
            if (delta < maxNegDelta)
            {
                maxNegDelta = delta;
                senderIdx = i;
            }
        }
        if (senderIdx < 0) return null;

        var amountSol = (decimal)targetDelta / 1_000_000_000m;
        return new WalletFunderInfo(
            FunderAddress: accountKeys[senderIdx],
            AmountSol: amountSol,
            Slot: (long?)tx.Slot,
            BlockTime: oldest.BlockTime,
            Signature: oldest.Signature);
    }

    private static List<WalletSignature> Map(IReadOnlyList<Solnet.Rpc.Models.SignatureStatusInfo> sigs) =>
        sigs.Select(s => new WalletSignature(s.Signature, s.BlockTime.HasValue ? (long?)s.BlockTime.Value : null)).ToList();
}
