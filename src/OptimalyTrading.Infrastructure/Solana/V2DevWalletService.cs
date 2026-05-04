using System.Diagnostics;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Enums;
using Solnet.Rpc;
using Solnet.Rpc.Types;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// V2 Dev Wallet score (0-10).
/// Kombinuje:
///  - getSignaturesForAddress (RPC, 1× per wallet, cached 30 min) — lifetime tx count + první timestamp
///  - getBalance (RPC) — SOL balance
///  - DB count za 24h od stejného devWalletu — burst pattern
/// Built-in retry: 3-tier exp backoff (0s → 2s → 5s → 12s) jako V1.
/// </summary>
public sealed class V2DevWalletService : IV2DevWalletService
{
    private const int SignaturesLimit = 1000;

    private static readonly TimeSpan[] RetryDelays =
    [
        TimeSpan.FromSeconds(2),
        TimeSpan.FromSeconds(5),
        TimeSpan.FromSeconds(12)
    ];

    private readonly IRpcClient _rpc;
    private readonly DevWalletCache _cache;
    private readonly IPumpPortalEventRepository _eventRepo;
    private readonly ILogger<V2DevWalletService> _logger;

    public V2DevWalletService(
        IRpcClient rpc,
        DevWalletCache cache,
        IPumpPortalEventRepository eventRepo,
        ILogger<V2DevWalletService> logger)
    {
        _rpc = rpc;
        _cache = cache;
        _eventRepo = eventRepo;
        _logger = logger;
    }

    public async Task<V2DevWalletCheckResult> CheckAsync(string mint, string devWallet, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var fail = V2FailReason.None;
        var notes = new List<string>();
        int totalTokens = 0, walletAge = -1;
        decimal solBalance = 0m;

        try
        {
            // 1) Cache hit nebo paralelni RPC.
            var cached = _cache.TryGet(devWallet);
            if (cached != null)
            {
                totalTokens = cached.TotalTxCount;
                walletAge = cached.WalletAgeDays;
                solBalance = cached.SolBalance;
            }
            else
            {
                var sigsTask = GetSignaturesWithRetryAsync(devWallet, ct);
                var balanceTask = GetBalanceWithRetryAsync(devWallet, ct);
                await Task.WhenAll(sigsTask, balanceTask);

                var sigs = await sigsTask;
                var balance = await balanceTask;

                if (sigs == null)
                {
                    fail |= V2FailReason.SignaturesRpcUnavailable;
                    notes.Add("getSignaturesForAddress unavailable");
                }
                else
                {
                    totalTokens = sigs.Count;
                    var oldestBlockTime = sigs.Where(s => s.BlockTime.HasValue).Min(s => (long?)s.BlockTime!.Value);
                    if (oldestBlockTime.HasValue)
                    {
                        var firstTx = DateTimeOffset.FromUnixTimeSeconds(oldestBlockTime.Value).UtcDateTime;
                        walletAge = (int)(DateTime.UtcNow - firstTx).TotalDays;
                    }
                }

                if (balance == null)
                {
                    fail |= V2FailReason.BalanceRpcUnavailable;
                    notes.Add("getBalance unavailable");
                }
                else
                {
                    solBalance = balance.Value / 1_000_000_000m; // lamports → SOL
                }

                _cache.Set(devWallet, new DevWalletCache.Entry(totalTokens, Math.Max(0, walletAge), solBalance, DateTime.UtcNow));
            }

            // 2) DB query — burst pattern za 24h od stejného devu (vždy fresh, nikdy cache).
            var since24h = DateTime.UtcNow.AddHours(-24);
            var recent24h = await _eventRepo.CountByDevWalletSinceAsync(devWallet, since24h, ct);

            // 3) Score calculation.
            var score = CalculateScore(totalTokens, recent24h, walletAge, solBalance, ref fail);

            sw.Stop();

            return new V2DevWalletCheckResult
            {
                Mint = mint,
                DevWallet = devWallet,
                TotalTokensCount = totalTokens,
                RecentTokensCount = recent24h,
                WalletAgeDays = Math.Max(0, walletAge),
                SolBalance = solBalance,
                Score = score,
                FailReasons = fail,
                Notes = notes.Count > 0 ? string.Join("; ", notes) : null,
                DurationMs = (int)sw.ElapsedMilliseconds,
                CheckedAtUtc = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "V2 check failed for mint {Mint} dev {Dev}", mint, devWallet);
            sw.Stop();
            return new V2DevWalletCheckResult
            {
                Mint = mint,
                DevWallet = devWallet,
                FailReasons = fail | V2FailReason.Exception,
                Notes = $"exception: {ex.GetType().Name}",
                DurationMs = (int)sw.ElapsedMilliseconds,
                Score = 0
            };
        }
    }

    /// <summary>
    /// Pure score logic — testovatelne. Vraci 0-10 a setuje fail flagy podle penalt.
    /// </summary>
    internal static int CalculateScore(int totalTokens, int recent24h, int walletAgeDays, decimal solBalance, ref V2FailReason fail)
    {
        var score = 10;

        // Lifetime token count penalty
        if (totalTokens > 50) { score -= 5; fail |= V2FailReason.SerialCreatorExtreme; }
        else if (totalTokens > 20) { score -= 3; fail |= V2FailReason.SerialCreatorHigh; }
        else if (totalTokens > 10) { score -= 1; }

        // Burst pattern penalty
        if (recent24h > 5) { score -= 3; fail |= V2FailReason.BurstCreatorExtreme; }
        else if (recent24h > 2) { score -= 1; fail |= V2FailReason.BurstCreatorMild; }

        // Wallet age penalty/bonus
        if (walletAgeDays >= 0)
        {
            if (walletAgeDays < 1) { score -= 3; fail |= V2FailReason.BrandNewWallet; }
            else if (walletAgeDays < 7) { score -= 1; fail |= V2FailReason.YoungWallet; }
            else if (walletAgeDays > 60) { score += 1; }
        }

        // SOL balance bonus/penalty
        if (solBalance > 5m) { score += 1; }
        else if (solBalance < 0.1m) { score -= 1; fail |= V2FailReason.DrainedWallet; }

        return Math.Clamp(score, 0, 10);
    }

    private async Task<IReadOnlyList<Solnet.Rpc.Models.SignatureStatusInfo>?> GetSignaturesWithRetryAsync(string address, CancellationToken ct)
    {
        var attempt = await _rpc.GetSignaturesForAddressAsync(address, SignaturesLimit, commitment: Commitment.Confirmed);
        // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
        if (attempt.WasSuccessful && attempt.Result != null) return attempt.Result;

        foreach (var delay in RetryDelays)
        {
            try { await Task.Delay(delay, ct); }
            catch (OperationCanceledException) { return null; }

            attempt = await _rpc.GetSignaturesForAddressAsync(address, SignaturesLimit, commitment: Commitment.Confirmed);
            // suppress-ASY001: Solnet RequestResult.Result je property (ne Task.Result)
            if (attempt.WasSuccessful && attempt.Result != null) return attempt.Result;
        }

        return null;
    }

    private async Task<ulong?> GetBalanceWithRetryAsync(string address, CancellationToken ct)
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
}
