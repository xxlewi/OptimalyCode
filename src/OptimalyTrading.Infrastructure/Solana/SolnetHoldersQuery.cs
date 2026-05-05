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
    private readonly Application.Interfaces.IHeliusUsageTracker _usage;

    public SolnetHoldersQuery(IRpcClient rpc, Application.Interfaces.IHeliusUsageTracker usage)
    {
        _rpc = rpc;
        _usage = usage;
    }

    public async Task<IReadOnlyList<TokenHolder>?> GetLargestHoldersAsync(string mint, CancellationToken ct = default)
    {
        var attempt = await _rpc.GetTokenLargestAccountsAsync(mint, Commitment.Confirmed);
        _usage.Track(Application.Interfaces.HeliusUsageSource.V3, isError: !attempt.WasSuccessful);
        // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
        if (attempt.WasSuccessful && attempt.Result?.Value != null) return Map(attempt.Result.Value);

        foreach (var delay in RetryDelays)
        {
            try { await Task.Delay(delay, ct); }
            catch (OperationCanceledException) { return null; }

            attempt = await _rpc.GetTokenLargestAccountsAsync(mint, Commitment.Confirmed);
            _usage.Track(Application.Interfaces.HeliusUsageSource.V3, isError: !attempt.WasSuccessful);
            // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
            if (attempt.WasSuccessful && attempt.Result?.Value != null) return Map(attempt.Result.Value);
        }
        return null;
    }

    public async Task<TokenSupplyInfo?> GetSupplyAsync(string mint, CancellationToken ct = default)
    {
        var attempt = await _rpc.GetTokenSupplyAsync(mint, Commitment.Confirmed);
        _usage.Track(Application.Interfaces.HeliusUsageSource.V3, isError: !attempt.WasSuccessful);
        // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
        if (attempt.WasSuccessful && attempt.Result?.Value != null) return MapSupply(attempt.Result.Value);

        foreach (var delay in RetryDelays)
        {
            try { await Task.Delay(delay, ct); }
            catch (OperationCanceledException) { return null; }

            attempt = await _rpc.GetTokenSupplyAsync(mint, Commitment.Confirmed);
            _usage.Track(Application.Interfaces.HeliusUsageSource.V3, isError: !attempt.WasSuccessful);
            // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
            if (attempt.WasSuccessful && attempt.Result?.Value != null) return MapSupply(attempt.Result.Value);
        }
        return null;
    }

    public async Task<IReadOnlyDictionary<string, string>?> GetTokenAccountOwnersAsync(IReadOnlyList<string> tokenAccountAddresses, CancellationToken ct = default)
    {
        if (tokenAccountAddresses.Count == 0) return new Dictionary<string, string>();

        var attempt = await _rpc.GetMultipleAccountsAsync(
            tokenAccountAddresses.ToList(),
            commitment: Commitment.Confirmed);
        // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
        if (attempt.WasSuccessful && attempt.Result?.Value != null)
        {
            return MapOwners(tokenAccountAddresses, attempt.Result.Value);
        }

        foreach (var delay in RetryDelays)
        {
            try { await Task.Delay(delay, ct); }
            catch (OperationCanceledException) { return null; }

            attempt = await _rpc.GetMultipleAccountsAsync(
                tokenAccountAddresses.ToList(),
                commitment: Commitment.Confirmed);
            // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
            if (attempt.WasSuccessful && attempt.Result?.Value != null)
            {
                return MapOwners(tokenAccountAddresses, attempt.Result.Value);
            }
        }
        return null;
    }

    /// <summary>
    /// Map token account addresses → owner addresses.
    /// SPL Token Account layout (165 bytes legacy SPL Token i Token-2022 base):
    ///   bytes 0-31  = mint pubkey
    ///   bytes 32-63 = owner pubkey  ← extrahujeme
    ///   bytes 64-71 = amount (u64)
    ///   ...
    /// Vraci jen accounts kde umime spravne parsovat owner (zbytek se vyradi).
    /// </summary>
    internal static IReadOnlyDictionary<string, string> MapOwners(
        IReadOnlyList<string> addresses,
        IReadOnlyList<Solnet.Rpc.Models.AccountInfo?> accounts)
    {
        var map = new Dictionary<string, string>();
        for (var i = 0; i < addresses.Count && i < accounts.Count; i++)
        {
            var account = accounts[i];
            if (account?.Data == null || account.Data.Count == 0) continue;

            try
            {
                var rawData = Convert.FromBase64String(account.Data[0]);
                if (rawData.Length < 64) continue;

                // Owner = bytes 32-63 (Pubkey 32 bytes), encoded jako base58.
                var ownerBytes = new byte[32];
                Array.Copy(rawData, 32, ownerBytes, 0, 32);
                var ownerBase58 = Solnet.Wallet.Utilities.Encoders.Base58.EncodeData(ownerBytes);
                map[addresses[i]] = ownerBase58;
            }
            catch
            {
                // skip — invalid layout
            }
        }
        return map;
    }

    private static List<TokenHolder> Map(IReadOnlyList<Solnet.Rpc.Models.LargeTokenAccount> accounts) =>
        accounts.Select(a => new TokenHolder(
            TokenAccountAddress: a.Address ?? "",
            // OwnerAddress zustava prazdny — zjistime az batch via GetTokenAccountOwnersAsync.
            OwnerAddress: "",
            UiAmount: a.AmountDecimal
        )).ToList();

    private static TokenSupplyInfo MapSupply(Solnet.Rpc.Models.TokenBalance supply) =>
        new TokenSupplyInfo(
            UiAmount: supply.AmountDecimal,
            Decimals: supply.Decimals);
}
