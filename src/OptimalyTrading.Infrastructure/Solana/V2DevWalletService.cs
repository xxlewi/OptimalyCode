using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Enums;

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
    // Lock timeout — pokud worker zemre pred Release, dalsi waiter ceka max 30s, pak fallback.
    private static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(30);

    // Per-wallet lock — zabrani 2 paralelnim workerum udelat duplicitni RPC pro stejny dev wallet.
    // Cleanup po Release: pokud nikdo nedrzi lock (CurrentCount==1) a zadny waiter, odstranime z dictionary.
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> WalletLocks = new();

    private readonly ISolanaWalletQuery _wallet;
    private readonly IDevWalletCache _cache;
    private readonly IPumpPortalEventRepository _eventRepo;
    private readonly ILogger<V2DevWalletService> _logger;
    private readonly V2ScoreThresholds _thresholds;

    public V2DevWalletService(
        ISolanaWalletQuery wallet,
        IDevWalletCache cache,
        IPumpPortalEventRepository eventRepo,
        ILogger<V2DevWalletService> logger,
        IOptions<SolanaOptions> options)
    {
        _wallet = wallet;
        _cache = cache;
        _eventRepo = eventRepo;
        _logger = logger;
        _thresholds = options.Value.V2Thresholds;
    }

    public async Task<V2DevWalletCheckResult> CheckAsync(string mint, string devWallet, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var fail = V2FailReason.None;
        var notes = new List<string>();
        int totalTokens = 0, walletAge = -1;
        decimal solBalance = 0m;

        var cacheHit = false;
        var lockAcquired = false;
        var walletLock = WalletLocks.GetOrAdd(devWallet, _ => new SemaphoreSlim(1, 1));
        try
        {
            // 1a) First-pass cache check (lock-free).
            var cached = _cache.TryGet(devWallet);
            if (cached != null)
            {
                cacheHit = true;
                totalTokens = cached.TotalTxCount;
                walletAge = cached.WalletAgeDays;
                solBalance = cached.SolBalance;
            }
            else
            {
                // Per-wallet lock: pokud 2 workery se trefi soubezne stejny wallet,
                // jen 1 udela RPC; druhy pocka a najde data v cache.
                // Timeout fallback — pokud lock je stuck (worker died pred Release), nezablokujeme se forever.
                lockAcquired = await walletLock.WaitAsync(LockTimeout, ct);
                if (!lockAcquired)
                {
                    _logger.LogWarning("V2 lock timeout (30s) for dev wallet {Wallet} — fallback bez locking", devWallet);
                    // Pokracujeme bez locku — duplicitni RPC je better than deadlock.
                }

                // 1b) Re-check cache po acquire — mohl predesly worker uz fillnut.
                cached = _cache.TryGet(devWallet);
                if (cached != null)
                {
                    cacheHit = true;
                    totalTokens = cached.TotalTxCount;
                    walletAge = cached.WalletAgeDays;
                    solBalance = cached.SolBalance;
                }
                else
                {
                var sigsTask = _wallet.GetSignaturesAsync(devWallet, SignaturesLimit, ct);
                var balanceTask = _wallet.GetBalanceLamportsAsync(devWallet, ct);
                await Task.WhenAll(sigsTask, balanceTask);

                var sigs = await sigsTask;
                var balance = await balanceTask;

                var sigsOk = sigs != null;
                var balanceOk = balance != null;

                if (!sigsOk)
                {
                    fail |= V2FailReason.SignaturesRpcUnavailable;
                    notes.Add("getSignaturesForAddress unavailable");
                }
                else
                {
                    totalTokens = sigs!.Count;
                    var oldestBlockTime = sigs.Where(s => s.BlockTime.HasValue).Min(s => (long?)s.BlockTime!.Value);
                    if (oldestBlockTime.HasValue)
                    {
                        var firstTx = DateTimeOffset.FromUnixTimeSeconds(oldestBlockTime.Value).UtcDateTime;
                        walletAge = (int)(DateTime.UtcNow - firstTx).TotalDays;
                    }
                    // Bug #2 fix: sigs jsou jen poslední N (limit). Pokud doslo k limitu, age je nepresny.
                    if (sigs.Count >= SignaturesLimit)
                    {
                        fail |= V2FailReason.WalletDataIncomplete;
                        notes.Add($"sigs limit reached ({SignaturesLimit}) — wallet age inaccurate");
                    }
                }

                if (!balanceOk)
                {
                    fail |= V2FailReason.BalanceRpcUnavailable;
                    notes.Add("getBalance unavailable");
                }
                else
                {
                    solBalance = balance!.Value / 1_000_000_000m; // lamports → SOL
                }

                    // CACHE jen pokud OBA RPC calls uspely — jinak by partial-fail data
                    // zustaly v cache 30 min a maskovaly skutecnou identitu walletu.
                    if (sigsOk && balanceOk)
                    {
                        _cache.Set(devWallet, new DevWalletCacheEntry(totalTokens, walletAge, solBalance, DateTime.UtcNow));
                        _cache.RecordMiss();
                    }
                }
            }
            if (cacheHit) _cache.RecordHit();

            // 2) DB query — burst pattern za 24h od stejného devu (vždy fresh, nikdy cache).
            // Zahrnuje aktualni token (DB persist je PRED V1 enqueue v PumpPortalClient).
            var since24h = DateTime.UtcNow.AddHours(-24);
            var recent24h = await _eventRepo.CountByDevWalletSinceAsync(devWallet, since24h, ct);

            // 3) Score calculation s tunitelnymi thresholds.
            var score = CalculateScore(totalTokens, recent24h, walletAge, solBalance, ref fail, _thresholds);

            // === Phase D: Dev reputation history adjustment ===
            // Lookup past tokens dev walletu + V4 outcomes → avg peak multiplier.
            // Verified successful dev (3+ past, avg peak ≥ 5×): +2 score.
            // Proven serial dumper (5+ past, avg peak < 1.5×): -3 score.
            decimal devAvgPeak = 0m;
            int devPastPumps = 0;
            int devPastCount = 0;
            try
            {
                var (pastCount, pumpCount, avgPeak) = await _eventRepo.GetDevHistoryAsync(devWallet, mint, ct);
                devPastCount = pastCount;
                devPastPumps = pumpCount;
                devAvgPeak = avgPeak;

                if (pastCount >= 3 && avgPeak >= 5m)
                {
                    score = Math.Min(10, score + 2);
                    fail |= V2FailReason.SuccessfulDevHistory;
                    notes.Add($"successful dev ({pumpCount}/{pastCount} pumps, avg peak {avgPeak:0.0}×)");
                }
                else if (pastCount >= 5 && avgPeak < 1.5m && avgPeak > 0m)
                {
                    score = Math.Max(0, score - 3);
                    fail |= V2FailReason.PoorDevHistory;
                    notes.Add($"poor dev history ({pastCount} tokens, avg peak {avgPeak:0.0}×)");
                }
            }
            catch (Exception devHistEx)
            {
                _logger.LogDebug(devHistEx, "Dev history lookup failed for {Dev}", devWallet);
            }

            sw.Stop();

            return new V2DevWalletCheckResult
            {
                Mint = mint,
                DevWallet = devWallet,
                TotalTokensCount = totalTokens,
                RecentTokensCount = recent24h,
                WalletAgeDays = walletAge, // -1 = unknown (RPC failure), zachovavame sentinel pro analytics
                SolBalance = solBalance,
                Score = score,
                FailReasons = fail,
                Notes = notes.Count > 0 ? string.Join("; ", notes) : null,
                DurationMs = (int)sw.ElapsedMilliseconds,
                CheckedAtUtc = DateTime.UtcNow,
                DevAvgPeakMultiplier = devAvgPeak,
                DevPastPumpCount = devPastPumps,
                DevPastTokensCount = devPastCount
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
        finally
        {
            if (lockAcquired)
            {
                walletLock.Release();
                // Cleanup: pokud nikdo nedrzi lock A neni waiter, odstranime z dictionary.
                // Race condition okay — pokud nekdo paralelne GetOrAdd vyrobi novy lock, je benign.
                if (walletLock.CurrentCount == 1)
                {
                    WalletLocks.TryRemove(new KeyValuePair<string, SemaphoreSlim>(devWallet, walletLock));
                }
            }
        }
    }

    /// <summary>
    /// Pure score logic s defaultními thresholds (backward compat pro existující testy).
    /// </summary>
    internal static int CalculateScore(int totalTokens, int recent24h, int walletAgeDays, decimal solBalance, ref V2FailReason fail) =>
        CalculateScore(totalTokens, recent24h, walletAgeDays, solBalance, ref fail, new V2ScoreThresholds());

    /// <summary>
    /// Pure score logic s tunitelnými thresholds — testovatelne. Vraci 0-10 a setuje fail flagy.
    /// Guards: pokud RPC pro signatures/balance selhal, neaplikujeme appropriate penalty
    /// (jinak bychom signalizovali falesny "drained" / "brand new" pro RPC outage).
    /// </summary>
    internal static int CalculateScore(int totalTokens, int recent24h, int walletAgeDays, decimal solBalance, ref V2FailReason fail, V2ScoreThresholds t)
    {
        var score = 10;
        var sigsAvailable = !fail.HasFlag(V2FailReason.SignaturesRpcUnavailable);
        var balanceAvailable = !fail.HasFlag(V2FailReason.BalanceRpcUnavailable);
        var ageReliable = sigsAvailable && !fail.HasFlag(V2FailReason.WalletDataIncomplete);

        // Lifetime token count penalty — jen pokud RPC OK
        if (sigsAvailable)
        {
            if (totalTokens > t.SerialExtremeTokens) { score -= 5; fail |= V2FailReason.SerialCreatorExtreme; }
            else if (totalTokens > t.SerialHighTokens) { score -= 3; fail |= V2FailReason.SerialCreatorHigh; }
            else if (totalTokens > t.SerialMildTokens) { score -= 1; }
        }

        // Burst pattern (DB-based, vždy reliable)
        if (recent24h > t.BurstExtremeTokens) { score -= 3; fail |= V2FailReason.BurstCreatorExtreme; }
        else if (recent24h > t.BurstMildTokens) { score -= 1; fail |= V2FailReason.BurstCreatorMild; }

        // Wallet age
        if (ageReliable && walletAgeDays >= 0)
        {
            if (walletAgeDays < t.BrandNewMaxDays) { score -= 3; fail |= V2FailReason.BrandNewWallet; }
            else if (walletAgeDays < t.YoungMaxDays) { score -= 1; fail |= V2FailReason.YoungWallet; }
            else if (walletAgeDays > t.ExperiencedMinDays) { score += 1; }
        }

        // SOL balance
        if (balanceAvailable)
        {
            if (solBalance > t.HighSolBalance) { score += 1; }
            else if (solBalance < t.DrainedSolBalance) { score -= 1; fail |= V2FailReason.DrainedWallet; }
        }

        return Math.Clamp(score, 0, 10);
    }

}
