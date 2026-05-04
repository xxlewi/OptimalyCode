using OptimalyTrading.Application.Interfaces;
using Solnet.Rpc;
using Solnet.Rpc.Types;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Production adapter: ISolanaTokenQuery → Solnet IRpcClient s built-in retry logikou
/// (3-tier exponential backoff 2s/5s/12s) + Commitment.Processed pro nejnižší lag.
/// </summary>
public sealed class SolnetTokenQuery : ISolanaTokenQuery
{
    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(12)
    ];

    private readonly IRpcClient _rpc;

    public SolnetTokenQuery(IRpcClient rpc)
    {
        _rpc = rpc;
    }

    public async Task<SolanaAccountInfo?> GetAccountInfoAsync(string address, CancellationToken ct = default)
    {
        var attempt = await _rpc.GetAccountInfoAsync(address, Commitment.Processed);
        // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
        if (attempt.WasSuccessful && attempt.Result?.Value != null)
        {
            return Map(attempt.Result.Value);
        }

        foreach (var delay in RetryDelays)
        {
            try { await Task.Delay(delay, ct); }
            catch (OperationCanceledException) { return null; }

            attempt = await _rpc.GetAccountInfoAsync(address, Commitment.Processed);
            // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
            if (attempt.WasSuccessful && attempt.Result?.Value != null)
            {
                return Map(attempt.Result.Value);
            }
        }
        return null;
    }

    private static SolanaAccountInfo? Map(Solnet.Rpc.Models.AccountInfo info)
    {
        var data = info.Data?.FirstOrDefault();
        if (string.IsNullOrEmpty(data)) return null;
        return new SolanaAccountInfo(data, info.Owner ?? "");
    }
}
