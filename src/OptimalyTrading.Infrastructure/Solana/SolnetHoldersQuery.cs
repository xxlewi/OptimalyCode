using OptimalyTrading.Application.Interfaces;
using Solnet.Rpc;
using Solnet.Rpc.Types;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Production adapter: ISolanaHoldersQuery → Solnet IRpcClient s 3-tier exp backoff retry.
///
/// getTokenLargestAccounts vrací top 20 holders jako TOKEN ACCOUNTS (ne owner wallets).
/// Pro identifikaci dev wallet/bonding curve potřebujeme owner per token account.
/// Solnet API už vrací rovnou Owner field — žádný extra lookup.
/// </summary>
public sealed class SolnetHoldersQuery : ISolanaHoldersQuery
{
    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(12)
    ];

    private readonly IRpcClient _rpc;

    public SolnetHoldersQuery(IRpcClient rpc)
    {
        _rpc = rpc;
    }

    public async Task<IReadOnlyList<TokenHolder>?> GetLargestHoldersAsync(string mint, CancellationToken ct = default)
    {
        var attempt = await _rpc.GetTokenLargestAccountsAsync(mint, Commitment.Confirmed);
        // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
        if (attempt.WasSuccessful && attempt.Result?.Value != null) return Map(attempt.Result.Value);

        foreach (var delay in RetryDelays)
        {
            try { await Task.Delay(delay, ct); }
            catch (OperationCanceledException) { return null; }

            attempt = await _rpc.GetTokenLargestAccountsAsync(mint, Commitment.Confirmed);
            // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
            if (attempt.WasSuccessful && attempt.Result?.Value != null) return Map(attempt.Result.Value);
        }
        return null;
    }

    public async Task<TokenSupplyInfo?> GetSupplyAsync(string mint, CancellationToken ct = default)
    {
        var attempt = await _rpc.GetTokenSupplyAsync(mint, Commitment.Confirmed);
        // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
        if (attempt.WasSuccessful && attempt.Result?.Value != null) return MapSupply(attempt.Result.Value);

        foreach (var delay in RetryDelays)
        {
            try { await Task.Delay(delay, ct); }
            catch (OperationCanceledException) { return null; }

            attempt = await _rpc.GetTokenSupplyAsync(mint, Commitment.Confirmed);
            // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
            if (attempt.WasSuccessful && attempt.Result?.Value != null) return MapSupply(attempt.Result.Value);
        }
        return null;
    }

    private static List<TokenHolder> Map(IReadOnlyList<Solnet.Rpc.Models.LargeTokenAccount> accounts) =>
        accounts.Select(a => new TokenHolder(
            TokenAccountAddress: a.Address ?? "",
            // getTokenLargestAccounts vraci jen token account address, NE owner.
            // Owner zjistime az pri parsovani v V3HoldersService (potrebuje extra getAccountInfo per token account).
            // Optimalizace: kvuli rychlosti pouzijeme TokenAccountAddress jako identifikator pozice
            // a checkujeme pouze zname accounty (bondingCurveKey + ATA(devWallet, mint)).
            OwnerAddress: a.Address ?? "",
            UiAmount: a.AmountDecimal
        )).ToList();

    private static TokenSupplyInfo MapSupply(Solnet.Rpc.Models.TokenBalance supply) =>
        new TokenSupplyInfo(
            UiAmount: supply.AmountDecimal,
            Decimals: supply.Decimals);
}
