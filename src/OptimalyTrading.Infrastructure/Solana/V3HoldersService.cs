using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Enums;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// V3 Holders score (0-10).
/// Kombinuje top 20 holders z `getTokenLargestAccounts` + `getTokenSupply`:
///  - Top 10 koncentrace (mimo bonding curve) — whale risk
///  - Dev holding — dump/rugpull risk
///  - Bonding curve hold — token phase indicator (stuck nebo migrating)
///  - Single non-dev whale — dump leverage
/// Built-in retry je v SolnetHoldersQuery adapteru (3-tier exp backoff).
/// </summary>
public sealed class V3HoldersService : IV3HoldersService
{
    private static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(30);
    // Per-mint lock — zabrani 2 paralelnim workerum udelat duplicitni RPC pro stejny mint.
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> MintLocks = new();

    private readonly ISolanaHoldersQuery _holdersQuery;
    private readonly IMintHoldersCache _cache;
    private readonly ISmartWalletRepository _smartWalletRepo;
    private readonly IWalletFunderRepository _funderRepo;
    private readonly ILogger<V3HoldersService> _logger;
    private readonly V3ScoreThresholds _thresholds;

    public V3HoldersService(
        ISolanaHoldersQuery holdersQuery,
        IMintHoldersCache cache,
        ISmartWalletRepository smartWalletRepo,
        IWalletFunderRepository funderRepo,
        ILogger<V3HoldersService> logger,
        IOptions<SolanaOptions> options)
    {
        _holdersQuery = holdersQuery;
        _cache = cache;
        _smartWalletRepo = smartWalletRepo;
        _funderRepo = funderRepo;
        _logger = logger;
        _thresholds = options.Value.V3Thresholds;
    }

    public async Task<V3HoldersCheckResult> CheckAsync(string mint, string devWallet, string bondingCurveKey, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var fail = V3FailReason.None;
        var notes = new List<string>();
        decimal top10Pct = 0, devPct = 0, bcPct = 0, topNonDevBcPct = 0;
        int holdersTopN = 0;
        IReadOnlyList<TokenHolder> resolvedHoldersForSnapshot = Array.Empty<TokenHolder>();
        decimal totalSupplyForSnapshot = 0m;

        var lockAcquired = false;
        var mintLock = MintLocks.GetOrAdd(mint, _ => new SemaphoreSlim(1, 1));

        try
        {
            // 1a) Lock-free cache check.
            var cached = _cache.TryGet(mint);
            if (cached != null)
            {
                _cache.RecordHit();
                top10Pct = cached.Top10ConcentrationPct;
                devPct = cached.DevHoldingPct;
                bcPct = cached.BondingCurvePct;
                topNonDevBcPct = cached.TopHolderPct;
                holdersTopN = cached.HoldersTopN;
            }
            else
            {
                // 1b) Per-mint lock — zabrani 2 paralelnim workerum udelat duplicate RPC.
                lockAcquired = await mintLock.WaitAsync(LockTimeout, ct);
                if (!lockAcquired)
                {
                    _logger.LogWarning("V3 lock timeout for mint {Mint} — fallback bez locking", mint);
                }

                // 1c) Re-check cache po lock acquire.
                cached = _cache.TryGet(mint);
                if (cached != null)
                {
                    _cache.RecordHit();
                    top10Pct = cached.Top10ConcentrationPct;
                    devPct = cached.DevHoldingPct;
                    bcPct = cached.BondingCurvePct;
                    topNonDevBcPct = cached.TopHolderPct;
                    holdersTopN = cached.HoldersTopN;
                }
                else
                {
                    // 1d) Real RPC fetch.
                    var holdersTask = _holdersQuery.GetLargestHoldersAsync(mint, ct);
                    var supplyTask = _holdersQuery.GetSupplyAsync(mint, ct);
                    await Task.WhenAll(holdersTask, supplyTask);

                    var holders = await holdersTask;
                    var supply = await supplyTask;

                    if (holders == null)
                    {
                        fail |= V3FailReason.HoldersRpcUnavailable;
                        notes.Add("getTokenLargestAccounts unavailable");
                    }
                    if (supply == null || supply.UiAmount <= 0m)
                    {
                        fail |= V3FailReason.SupplyRpcUnavailable;
                        notes.Add("getTokenSupply unavailable or zero");
                    }

                    if (holders != null && supply != null && supply.UiAmount > 0m)
                    {
                        holdersTopN = holders.Count;

                        // 2-step lookup: getTokenLargestAccounts vraci TOKEN ACCOUNT addresses.
                        // Batch owner lookup pres getMultipleAccounts.
                        var addresses = holders.Select(h => h.TokenAccountAddress).Where(a => !string.IsNullOrEmpty(a)).ToList();
                        var owners = await _holdersQuery.GetTokenAccountOwnersAsync(addresses, ct);
                        var ownersWithFallback = owners ?? new Dictionary<string, string>();

                        var resolvedHolders = holders.Select(h => new TokenHolder(
                            TokenAccountAddress: h.TokenAccountAddress,
                            OwnerAddress: ownersWithFallback.TryGetValue(h.TokenAccountAddress, out var o) ? o : "",
                            UiAmount: h.UiAmount
                        )).ToList();

                        ComputePercentages(resolvedHolders, supply.UiAmount, devWallet, bondingCurveKey,
                            out top10Pct, out devPct, out bcPct, out topNonDevBcPct);

                        // Sprint network B — zachovat pro snapshot enrichment.
                        resolvedHoldersForSnapshot = resolvedHolders;
                        totalSupplyForSnapshot = supply.UiAmount;

                        // Cache jen pri full success (oba RPC OK).
                        _cache.Set(mint, new MintHoldersCacheEntry(top10Pct, devPct, bcPct, topNonDevBcPct, holdersTopN, DateTime.UtcNow));
                        _cache.RecordMiss();
                    }
                }
            }

            var baseScore = CalculateScore(top10Pct, devPct, bcPct, topNonDevBcPct, ref fail, _thresholds);

            // === Phase B: Enrich snapshot s wallet identity + score adjustments ===
            var topHolders = await BuildEnrichedSnapshotAsync(
                resolvedHoldersForSnapshot, totalSupplyForSnapshot, devWallet, bondingCurveKey, ct);

            var smartCount = topHolders.Count(h => h.Category == SmartWalletCategory.SmartMoney);
            var whaleCount = topHolders.Count(h => h.Category == SmartWalletCategory.Whale);
            var sniperCount = topHolders.Count(h => h.Category == SmartWalletCategory.Sniper);
            // Dev sub-wallet = Developer category, ALE NE the actual dev creator (creator != "sub-wallet").
            // "Sub-wallet" = jiný developer holder, často součást rug ringu (sneaky preload).
            var devSubWalletCount = topHolders.Count(h =>
                h.Category == SmartWalletCategory.Developer && !h.IsDeveloperWallet && !h.IsBondingCurve);

            // Network identity adjustments (jen pokud máme holders data — guard).
            var holdersDataAvailable = topHolders.Count > 0
                && !fail.HasFlag(V3FailReason.HoldersRpcUnavailable)
                && !fail.HasFlag(V3FailReason.SupplyRpcUnavailable);

            var adjustedScore = baseScore;
            if (holdersDataAvailable)
            {
                // Smart money holds → bullish bonus (max +2)
                if (smartCount > 0) adjustedScore += Math.Min(smartCount, 2);
                // Sniper bot holds → expected dump (-1 each, max -2)
                if (sniperCount > 0) adjustedScore -= Math.Min(sniperCount, 2);
                // Dev sub-wallet (sneaky preload — STRONG penalty -3 each, max -5)
                if (devSubWalletCount > 0) adjustedScore -= Math.Min(devSubWalletCount * 3, 5);

                // === Phase B: Rug ring funder pattern ===
                // Pokud ≥3 z top 20 holderů jsou financovány ze stejné funder wallet
                // → sneaky preload through proxy walletů. Strong penalty.
                var holderAddresses = topHolders
                    .Where(h => !h.IsDeveloperWallet && !h.IsBondingCurve)
                    .Select(h => h.OwnerAddress)
                    .ToList();
                if (holderAddresses.Count >= 3)
                {
                    var funderMap = await _funderRepo.GetFundersForAsync(holderAddresses, ct);
                    if (funderMap.Count >= 3)
                    {
                        var maxRingSize = funderMap.Values
                            .GroupBy(f => f)
                            .Max(g => g.Count());
                        if (maxRingSize >= 3)
                        {
                            adjustedScore -= 5;
                            fail |= V3FailReason.RugRingFunderPattern;
                            notes.Add($"rug-ring funder pattern ({maxRingSize}/{holderAddresses.Count} top holders shared funder)");
                        }
                    }
                }
            }
            adjustedScore = Math.Clamp(adjustedScore, 0, 10);

            sw.Stop();

            return new V3HoldersCheckResult
            {
                Mint = mint,
                DevWallet = devWallet,
                Top10ConcentrationPct = top10Pct,
                DevHoldingPct = devPct,
                BondingCurvePct = bcPct,
                TopHolderPct = topNonDevBcPct,
                HoldersTopN = holdersTopN,
                Score = adjustedScore,
                FailReasons = fail,
                Notes = notes.Count > 0 ? string.Join("; ", notes) : null,
                DurationMs = (int)sw.ElapsedMilliseconds,
                CheckedAtUtc = DateTime.UtcNow,
                TopHolders = topHolders,
                SmartMoneyHoldersCount = smartCount,
                WhaleHoldersCount = whaleCount,
                SniperHoldersCount = sniperCount,
                DeveloperSubWalletsCount = devSubWalletCount
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "V3 check failed for mint {Mint}", mint);
            sw.Stop();
            return new V3HoldersCheckResult
            {
                Mint = mint,
                DevWallet = devWallet,
                FailReasons = fail | V3FailReason.Exception,
                Notes = $"exception: {ex.GetType().Name}",
                DurationMs = (int)sw.ElapsedMilliseconds,
                Score = 0
            };
        }
        finally
        {
            if (lockAcquired)
            {
                mintLock.Release();
                if (mintLock.CurrentCount == 1)
                {
                    MintLocks.TryRemove(new KeyValuePair<string, SemaphoreSlim>(mint, mintLock));
                }
            }
        }
    }

    /// <summary>
    /// Build enriched holder snapshot s identity tagy z WalletNetworkBuilder.
    /// Pro každý top 20 holder zjistí kategorii (SmartMoney/Whale/Sniper/Developer/Unknown).
    /// </summary>
    private async Task<IReadOnlyList<HolderSnapshotItem>> BuildEnrichedSnapshotAsync(
        IReadOnlyList<TokenHolder> holders,
        decimal totalSupply,
        string devWallet,
        string bondingCurveKey,
        CancellationToken ct)
    {
        if (holders.Count == 0 || totalSupply <= 0m)
            return Array.Empty<HolderSnapshotItem>();

        // Bulk lookup smart wallets (35-1000 entries v cached map).
        var smartMap = await _smartWalletRepo.GetActiveMapAsync(ct);

        var result = new List<HolderSnapshotItem>(holders.Count);
        int rank = 1;
        foreach (var h in holders.OrderByDescending(x => x.UiAmount))
        {
            var pct = totalSupply > 0 ? Math.Round(100m * h.UiAmount / totalSupply, 2) : 0m;
            var isDev = h.TokenAccountAddress == devWallet || h.OwnerAddress == devWallet;
            var isBc = h.TokenAccountAddress == bondingCurveKey || h.OwnerAddress == bondingCurveKey;

            // Identity lookup — preferuj OwnerAddress, fallback na TokenAccountAddress.
            var lookupKey = !string.IsNullOrEmpty(h.OwnerAddress) ? h.OwnerAddress : h.TokenAccountAddress;
            var category = SmartWalletCategory.Unknown;
            if (!isBc && smartMap.TryGetValue(lookupKey, out var sw))
            {
                category = (SmartWalletCategory)sw.Category;
            }

            result.Add(new HolderSnapshotItem(
                Rank: rank++,
                TokenAccountAddress: h.TokenAccountAddress,
                OwnerAddress: h.OwnerAddress,
                UiAmount: h.UiAmount,
                PercentOfSupply: pct,
                Category: category,
                IsDeveloperWallet: isDev,
                IsBondingCurve: isBc));
        }

        return result;
    }

    /// <summary>
    /// Pure computation z holders listu: top 10 mimo BC, dev %, BC %, top non-dev/non-BC %.
    /// Note: getTokenLargestAccounts vrací TOKEN ACCOUNT addresses (ne owner wallets).
    /// Pro identifikaci dev wallet pozice v top 20 hledáme accounts s owner == devWallet.
    /// Pro Pump.fun bonding curve hledáme accounts s owner == bondingCurveKey (PDA).
    /// Solnet API ale vrací jen token account address — owner musí být extra check (LATER).
    /// V této verzi: matchujeme přímo Address proti devWallet/bondingCurveKey jako fallback.
    /// </summary>
    internal static void ComputePercentages(
        IReadOnlyList<TokenHolder> holders,
        decimal totalSupply,
        string devWallet,
        string bondingCurveKey,
        out decimal top10ConcentrationPct,
        out decimal devHoldingPct,
        out decimal bondingCurvePct,
        out decimal topNonDevBcPct)
    {
        if (totalSupply <= 0m)
        {
            top10ConcentrationPct = devHoldingPct = bondingCurvePct = topNonDevBcPct = 0m;
            return;
        }

        decimal devAmount = 0m, bcAmount = 0m, topNonDevBc = 0m;
        var nonDevBcAmounts = new List<decimal>();

        foreach (var h in holders)
        {
            // Match podle TokenAccount address NEBO owner address.
            var isDev = h.TokenAccountAddress == devWallet || h.OwnerAddress == devWallet;
            var isBc = h.TokenAccountAddress == bondingCurveKey || h.OwnerAddress == bondingCurveKey;

            if (isDev) devAmount += h.UiAmount;
            else if (isBc) bcAmount += h.UiAmount;
            else nonDevBcAmounts.Add(h.UiAmount);
        }

        // Top 10 koncentrace = top 10 amounts mimo BC (dev sčítáme do organic, není to BC).
        var top10Organic = holders
            .Where(h => h.TokenAccountAddress != bondingCurveKey && h.OwnerAddress != bondingCurveKey)
            .Select(h => h.UiAmount)
            .OrderByDescending(a => a)
            .Take(10)
            .Sum();

        top10ConcentrationPct = Pct(top10Organic, totalSupply);
        devHoldingPct = Pct(devAmount, totalSupply);
        bondingCurvePct = Pct(bcAmount, totalSupply);

        // Top single whale (mimo dev a BC).
        topNonDevBc = nonDevBcAmounts.OrderByDescending(a => a).FirstOrDefault();
        topNonDevBcPct = Pct(topNonDevBc, totalSupply);
    }

    private static decimal Pct(decimal amount, decimal supply) =>
        supply > 0 ? Math.Round(100m * amount / supply, 2) : 0m;

    /// <summary>
    /// Pure score logic. Phase-aware:
    /// - Fresh phase (bcPct > FreshPhaseBcThresholdPct): top10/whale penalty se neaplikuje
    ///   (sniper boti drzi vetsinu organic, je to natural ne risk).
    /// - Mature phase (bcPct ≤ threshold): top10/whale penalty plne aplikujeme.
    /// Dev holding penalty platí vzdy (skryty rugpull risk je relevantni v obou fazich).
    /// Guards: pokud RPC selhal, neaplikujeme zadne penalty (false negative prevention).
    /// </summary>
    internal static int CalculateScore(
        decimal top10Pct, decimal devPct, decimal bcPct, decimal topNonDevBcPct,
        ref V3FailReason fail,
        V3ScoreThresholds t)
    {
        var score = 10;
        var holdersAvailable = !fail.HasFlag(V3FailReason.HoldersRpcUnavailable)
            && !fail.HasFlag(V3FailReason.SupplyRpcUnavailable);

        if (holdersAvailable)
        {
            // Phase detection — fresh = BC stale drzi vetsinu = sniper natural state.
            var isFreshPhase = bcPct > t.FreshPhaseBcThresholdPct;

            // Top 10 koncentrace (jen mature phase)
            if (!isFreshPhase)
            {
                if (top10Pct > t.Top10ConcentrationExtremePct) { score -= 3; fail |= V3FailReason.Top10ConcentrationExtreme; }
                else if (top10Pct > t.Top10ConcentrationHighPct) { score -= 2; fail |= V3FailReason.Top10ConcentrationHigh; }
                else if (top10Pct > t.Top10ConcentrationMediumPct) { score -= 1; fail |= V3FailReason.Top10ConcentrationMedium; }
                else if (top10Pct > 0 && top10Pct < t.Top10ConcentrationGoodPct) { score += 1; }
            }

            // Dev holding penalty platí vzdy (rugpull risk).
            if (devPct > t.DevHoldingHighPct) { score -= 3; fail |= V3FailReason.DevHoldingHigh; }
            else if (devPct > t.DevHoldingMediumPct) { score -= 1; fail |= V3FailReason.DevHoldingMedium; }
            else if (devPct > 0 && devPct < t.DevHoldingGoodPct) { score += 1; }

            // Bonding curve
            if (bcPct > t.BondingCurveStuckPct) { score -= 2; fail |= V3FailReason.BondingCurveStuck; }
            else if (bcPct > 0 && bcPct < t.BondingCurveMigratingPct) { score += 1; }

            // Single whale (jen mature phase — fresh phase = sniper boti natural)
            if (!isFreshPhase && topNonDevBcPct > t.SingleWhalePct)
            {
                score -= 2;
                fail |= V3FailReason.SingleWhaleDetected;
            }
        }

        return Math.Clamp(score, 0, 10);
    }

    /// <summary>Backward-compat overload pro testy bez explicit thresholds.</summary>
    internal static int CalculateScore(decimal top10Pct, decimal devPct, decimal bcPct, decimal topNonDevBcPct, ref V3FailReason fail) =>
        CalculateScore(top10Pct, devPct, bcPct, topNonDevBcPct, ref fail, new V3ScoreThresholds());
}
