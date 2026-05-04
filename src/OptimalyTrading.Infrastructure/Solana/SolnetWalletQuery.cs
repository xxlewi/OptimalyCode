using OptimalyTrading.Application.Interfaces;
using Solnet.Rpc;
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

    private static List<WalletSignature> Map(IReadOnlyList<Solnet.Rpc.Models.SignatureStatusInfo> sigs) =>
        sigs.Select(s => new WalletSignature(s.Signature, s.BlockTime.HasValue ? (long?)s.BlockTime.Value : null)).ToList();
}
