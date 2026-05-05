using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Entities;
using OptimalyTrading.Domain.Enums;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Solana;

/// <summary>
/// Real adapter pro <see cref="IPipelineDataService"/> — čte data z DB (PumpPortal events,
/// V1 checks, V4 subscription manager, TokenProfile master view) a mapuje na UI DTO.
///
/// Strategie: in-memory snapshot refreshovaný 5s tickem, žádné per-render DB queries.
/// UI stránky (Pipeline.razor, atd.) se subscribují na OnPipelineUpdated event.
///
/// Trading metriky (active positions, P&L, bought today) → 0/empty — neobchodujeme reálně.
/// </summary>
public sealed class RealPipelineDataService : BackgroundService, IPipelineDataService
{
    private static readonly TimeSpan TickInterval = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan InitialDelay = TimeSpan.FromSeconds(2);
    private const int RecentEventsLimit = 3000;
    /// <summary>Skip token zůstane v Analysis stage tuto dobu (zvýrazněn červeně), pak přejde do Eliminated.</summary>
    private static readonly TimeSpan SkipLingerWindow = TimeSpan.FromMinutes(1);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IV4SubscriptionManager _v4Sub;
    private readonly ILogger<RealPipelineDataService> _logger;

    private List<TokenDto> _allTokens = new();
    private List<DecisionRecordDto> _decisions = new();
    private List<PositionDto> _activePositions = new();
    private List<PositionDto> _closedPositions = new();
    private PipelineStatsDto _stats = new();

    public event Action? OnPipelineUpdated;

    public RealPipelineDataService(
        IServiceScopeFactory scopeFactory,
        IV4SubscriptionManager v4Sub,
        ILogger<RealPipelineDataService> logger)
    {
        _scopeFactory = scopeFactory;
        _v4Sub = v4Sub;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("RealPipelineDataService starting, tick={Sec}s", TickInterval.TotalSeconds);

        try { await Task.Delay(InitialDelay, stoppingToken); }
        catch (OperationCanceledException) { return; }

        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RefreshAsync(stoppingToken); }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { _logger.LogError(ex, "RealPipelineDataService refresh failed"); }

            try { await Task.Delay(TickInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    private async Task RefreshAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var decisionRepo = scope.ServiceProvider.GetRequiredService<IDecisionLogRepository>();
        var positionRepo = scope.ServiceProvider.GetRequiredService<IPositionRepository>();

        var now = DateTime.UtcNow;
        var since24h = now.AddHours(-24);

        // 1) Recent token events (last 24h, max 500) — base list pro UI.
        var events = await db.PumpPortalCreateEvents
            .Where(e => e.ReceivedAtUtc >= since24h)
            .OrderByDescending(e => e.ReceivedAtUtc)
            .Take(RecentEventsLimit)
            .Select(e => new EventRow(e.Mint, e.Symbol, e.Name, e.TraderPublicKey, e.ReceivedAtUtc))
            .ToListAsync(ct);

        var mints = events.Select(e => e.Mint).Distinct().ToList();

        // 2) Latest V1 + TokenProfile per mint.
        var v1Map = await db.V1SecurityChecks
            .Where(c => mints.Contains(c.Mint))
            .GroupBy(c => c.Mint)
            .Select(g => g.OrderByDescending(c => c.CheckedAtUtc).First())
            .ToDictionaryAsync(c => c.Mint, c => c, ct);

        var profileMap = await db.TokenProfiles
            .Where(p => mints.Contains(p.Mint))
            .ToDictionaryAsync(p => p.Mint, p => p, ct);

        var tracked = _v4Sub.GetTrackedMints().ToHashSet();

        // 3) Map každý event → TokenDto.
        var tokens = new List<TokenDto>(events.Count);
        foreach (var ev in events)
        {
            v1Map.TryGetValue(ev.Mint, out var v1);
            profileMap.TryGetValue(ev.Mint, out var profile);
            tokens.Add(MapToken(ev, v1, profile, tracked.Contains(ev.Mint), now));
        }

        // 4) Stats agregace.
        var totalDetectedToday = await db.PumpPortalCreateEvents
            .CountAsync(e => e.ReceivedAtUtc >= since24h, ct);
        var firehoseLast60s = events.Count(e => (now - e.ReceivedAtUtc).TotalSeconds <= 60);
        var rejectedTotal = await db.V1SecurityChecks
            .CountAsync(c => c.CheckedAtUtc >= since24h && !c.PassedV1, ct);
        var passedTotal = await db.V1SecurityChecks
            .CountAsync(c => c.CheckedAtUtc >= since24h && c.PassedV1, ct);

        // Position stats — DryRun pozice z DB.
        var todayStart = now.Date;
        var boughtToday = await positionRepo.CountSinceAsync(todayStart, ct);
        var activePositionsCount = await positionRepo.CountOpenAsync(ct);
        var todayPnLUsd = await positionRepo.GetTodayRealizedPnLUsdAsync(ct);

        var stats = new PipelineStatsDto
        {
            TotalDetectedToday = totalDetectedToday,
            FirehoseLast60s = firehoseLast60s,
            InAnalysisNow = tracked.Count,
            AnalysisCapacity = _v4Sub.MaxCapacity,
            RejectedTotal = rejectedTotal,
            PassedTotal = passedTotal,
            BoughtToday = boughtToday,
            ActivePositions = activePositionsCount,
            TodayPnLUsd = todayPnLUsd,
            ProfitableTrades = 0,
            LossTrades = 0,
            RejectionBreakdown = new Dictionary<RejectReason, int>()
        };

        // 5) Decision log → DecisionRecordDto (max 200 recent).
        var decisionEntities = await decisionRepo.GetRecentAsync(200, ct);
        var decisions = decisionEntities.Select(MapDecision).ToList();

        // 6) Positions — open + closed last 30 days (rozšířeno z 24h pro retroaktivní backtest visibility).
        var openPositionsEnt = await positionRepo.GetOpenAsync(ct);
        var closedPositionsEnt = await positionRepo.GetClosedSinceAsync(now.AddDays(-30), ct);
        var openPositions = openPositionsEnt.Select(MapPosition).ToList();
        var closedPositions = closedPositionsEnt.Select(MapPosition).ToList();

        // 7) Atomic swap snapshot + notify subscribers.
        Interlocked.Exchange(ref _allTokens, tokens);
        Interlocked.Exchange(ref _decisions, decisions);
        Interlocked.Exchange(ref _activePositions, openPositions);
        Interlocked.Exchange(ref _closedPositions, closedPositions);
        _stats = stats;
        OnPipelineUpdated?.Invoke();
    }

    private static PositionDto MapPosition(PositionEntity p)
    {
        const decimal solUsd = 150m;
        var entryPriceUsd = p.EntryMarketCapSol > 0 ? p.EntryMarketCapSol * solUsd : 0m;
        var currentPriceUsd = p.CurrentMarketCapSol * solUsd;

        return new PositionDto
        {
            Id = MintToGuid(p.Mint + "_pos"),
            TokenId = MintToGuid(p.Mint),
            Ticker = string.IsNullOrEmpty(p.Symbol) ? "?" : p.Symbol,
            BoughtAtUtc = new DateTimeOffset(DateTime.SpecifyKind(p.EntryAtUtc, DateTimeKind.Utc)),
            ClosedAtUtc = p.ClosedAtUtc.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(p.ClosedAtUtc.Value, DateTimeKind.Utc))
                : (DateTimeOffset?)null,
            InvestedUsd = p.InvestedUsd,
            EntryPriceUsd = entryPriceUsd,
            CurrentPriceUsd = currentPriceUsd,
            RealizedProfitUsd = p.RealizedPnLUsd,
            UnrealizedProfitUsd = p.Status == (int)PositionStatus.Open
                ? p.InvestedUsd * (currentPriceUsd / Math.Max(entryPriceUsd, 1m) - 1m)
                : 0m,
            TakeProfit1Hit = p.TakeProfit1Hit,
            TakeProfit2Hit = p.TakeProfit2Hit,
            TakeProfit3Hit = p.TakeProfit3Hit,
            StopLossHit = p.StopLossHit,
            IsTimeExit = p.StopLossHit && (p.Notes?.Contains("time-exit") ?? false),
            IsTrailExit = p.StopLossHit && (p.Notes?.Contains("trail-exit") ?? false)
        };
    }

    private static DecisionRecordDto MapDecision(DecisionLogEntity d)
    {
        var bestPeak = Math.Max(
            Math.Max(d.PeakMultiplier1h ?? 0m, d.PeakMultiplier4h ?? 0m),
            d.PeakMultiplier24h ?? 0m);

        return new DecisionRecordDto
        {
            Id = MintToGuid(d.Mint),
            Ticker = string.IsNullOrEmpty(d.Symbol) ? "?" : d.Symbol,
            Address = d.Mint,
            CreatorWallet = d.DevWallet,
            Narrative = (Narrative)d.Narrative,
            DetectedAtUtc = new DateTimeOffset(DateTime.SpecifyKind(d.DetectedAtUtc, DateTimeKind.Utc)),
            DecisionAtUtc = new DateTimeOffset(DateTime.SpecifyKind(d.DecidedAtUtc, DateTimeKind.Utc)),
            DevWalletScore = d.V2Score,
            HolderScore = d.V3Score,
            VelocityScore = d.V4Score,
            SmartMoneyScore = d.V5Score,
            SocialScore = d.V6Score,
            NarrativeMultiplier = (double)d.NarrativeMultiplier,
            FinalScore = d.FinalScore / 10.0,
            OurDecision = (DecisionAction)d.Action,
            RejectReason = RejectReason.None,
            OurInvestedUsd = null,
            OurPnlUsd = null,
            OurExitMultiplier = null,
            PeakMultiplier = bestPeak,
            PeakAtUtc = d.RatedAtUtc.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(d.RatedAtUtc.Value, DateTimeKind.Utc))
                : (DateTimeOffset?)null,
            Rating = (DecisionRating)d.Rating
        };
    }

    public IReadOnlyList<TokenDto> GetTokensInStage(PipelineStage stage) =>
        _allTokens.Where(t => t.Stage == stage).ToList();

    public IReadOnlyList<TokenDto> GetAllPipelineTokens() => _allTokens;

    public TokenDto? GetTokenById(Guid id) => _allTokens.FirstOrDefault(t => t.Id == id);

    public IReadOnlyList<ScoreSnapshotDto> GetScoreHistory(Guid tokenId) =>
        Array.Empty<ScoreSnapshotDto>();

    public IReadOnlyList<PipelineEventDto> GetEvents(Guid tokenId) =>
        Array.Empty<PipelineEventDto>();

    public IReadOnlyList<PositionDto> GetActivePositions() => _activePositions;

    public IReadOnlyList<PositionDto> GetClosedPositions() => _closedPositions;

    public PositionDto? GetPositionById(Guid id) =>
        _activePositions.Concat(_closedPositions).FirstOrDefault(p => p.Id == id);

    public IReadOnlyList<DecisionRecordDto> GetDecisionHistory() => _decisions;

    public PipelineStatsDto GetStats() => _stats;

    public async Task<TokenDetailsDto?> GetTokenDetailsAsync(string mint, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(mint)) return null;

        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
        var decisionRepo = scope.ServiceProvider.GetRequiredService<IDecisionLogRepository>();

        // 1) Creator info (PumpPortal create event).
        var creator = await db.PumpPortalCreateEvents
            .Where(e => e.Mint == mint)
            .OrderBy(e => e.ReceivedAtUtc)
            .Select(e => new { e.Mint, e.Symbol, e.Name, e.TraderPublicKey, e.ReceivedAtUtc })
            .FirstOrDefaultAsync(ct);
        if (creator == null) return null;

        // 2) Latest V1 + TokenProfile.
        var v1 = await db.V1SecurityChecks
            .Where(c => c.Mint == mint)
            .OrderByDescending(c => c.CheckedAtUtc)
            .FirstOrDefaultAsync(ct);
        var profile = await db.TokenProfiles
            .FirstOrDefaultAsync(p => p.Mint == mint, ct);
        var isTracked = _v4Sub.GetTrackedMints().Contains(mint);

        var token = MapToken(
            new EventRow(creator.Mint, creator.Symbol, creator.Name, creator.TraderPublicKey, creator.ReceivedAtUtc),
            v1, profile, isTracked, DateTime.UtcNow);

        // 3) Score history z V4 checks (last 200, oldest → newest).
        var v4Rows = await db.V4VelocityChecks
            .Where(c => c.Mint == mint)
            .OrderByDescending(c => c.CheckedAtUtc)
            .Take(200)
            .Select(c => new
            {
                c.CheckedAtUtc,
                c.Score,
                c.MarketCapSolAtCheck
            })
            .ToListAsync(ct);
        var scoreHistory = v4Rows
            .OrderBy(r => r.CheckedAtUtc)
            .Select(r => new ScoreSnapshotDto
            {
                CapturedAtUtc = new DateTimeOffset(DateTime.SpecifyKind(r.CheckedAtUtc, DateTimeKind.Utc)),
                AgeSeconds = (int)(r.CheckedAtUtc - creator.ReceivedAtUtc).TotalSeconds,
                Score = r.Score,
                VelocityScore = r.Score
            })
            .ToList();

        // 4) Events timeline (create + V1 + first V4 + decision, chronologicky).
        var events = new List<PipelineEventDto>
        {
            new()
            {
                OccurredAtUtc = new DateTimeOffset(DateTime.SpecifyKind(creator.ReceivedAtUtc, DateTimeKind.Utc)),
                Category = "create",
                Description = $"Token {creator.Symbol} vytvořen na Pump.fun (creator {ShortAddress(creator.TraderPublicKey)})"
            }
        };
        if (v1 != null)
        {
            events.Add(new PipelineEventDto
            {
                OccurredAtUtc = new DateTimeOffset(DateTime.SpecifyKind(v1.CheckedAtUtc, DateTimeKind.Utc)),
                Category = v1.PassedV1 ? "pass" : "reject",
                Description = v1.PassedV1
                    ? "V1 Bezpečnost: PASS"
                    : $"V1 Bezpečnost: FAIL ({(V1FailReason)v1.FailReasons})"
            });
        }
        var firstV4 = await db.V4VelocityChecks
            .Where(c => c.Mint == mint && c.Score > 0)
            .OrderBy(c => c.CheckedAtUtc)
            .Select(c => new { c.CheckedAtUtc, c.Score })
            .FirstOrDefaultAsync(ct);
        if (firstV4 != null)
        {
            events.Add(new PipelineEventDto
            {
                OccurredAtUtc = new DateTimeOffset(DateTime.SpecifyKind(firstV4.CheckedAtUtc, DateTimeKind.Utc)),
                Category = "analysis",
                Description = $"V4 Velocity: první score = {firstV4.Score}/10"
            });
        }
        var decisionEntity = await db.DecisionLogs.FirstOrDefaultAsync(d => d.Mint == mint, ct);
        if (decisionEntity != null)
        {
            events.Add(new PipelineEventDto
            {
                OccurredAtUtc = new DateTimeOffset(DateTime.SpecifyKind(decisionEntity.DecidedAtUtc, DateTimeKind.Utc)),
                Category = "decide",
                Description = $"Decision: {(DecisionAction)decisionEntity.Action} (final score {decisionEntity.FinalScore}/150)"
            });
        }

        var decisionDto = decisionEntity != null ? MapDecision(decisionEntity) : null;

        // 5) Latest V2-V6 entities pro detail panely.
        var v2 = await db.V2DevWalletChecks
            .Where(c => c.Mint == mint)
            .OrderByDescending(c => c.CheckedAtUtc)
            .FirstOrDefaultAsync(ct);
        var v3 = await db.V3HoldersChecks
            .Where(c => c.Mint == mint)
            .OrderByDescending(c => c.CheckedAtUtc)
            .FirstOrDefaultAsync(ct);
        var v4Latest = await db.V4VelocityChecks
            .Where(c => c.Mint == mint)
            .OrderByDescending(c => c.CheckedAtUtc)
            .FirstOrDefaultAsync(ct);
        var v5 = await db.V5SmartMoneyChecks
            .Where(c => c.Mint == mint)
            .OrderByDescending(c => c.CheckedAtUtc)
            .FirstOrDefaultAsync(ct);
        var v6 = await db.V6SocialChecks
            .Where(c => c.Mint == mint)
            .OrderByDescending(c => c.CheckedAtUtc)
            .FirstOrDefaultAsync(ct);

        // 6) V4 outcomes aggregate (kolik checků s OutcomeStatus 1=Pump / 3=Dump).
        var outcomes = await db.V4VelocityChecks
            .Where(c => c.Mint == mint && c.OutcomeStatus1h > 0)
            .GroupBy(c => 1)
            .Select(g => new
            {
                Pump = g.Count(c => c.OutcomeStatus1h == 1),
                Dump = g.Count(c => c.OutcomeStatus1h == 3)
            })
            .FirstOrDefaultAsync(ct);

        // 7) V7 narrative state per kategorie tokenu (pokud klasifikován).
        NarrativeStateEntity? narrativeState = null;
        if (profile != null && profile.NarrativeCategory > 0)
        {
            narrativeState = await db.NarrativeStates
                .Where(s => s.Category == profile.NarrativeCategory)
                .OrderByDescending(s => s.ComputedAtUtc)
                .FirstOrDefaultAsync(ct);
        }

        // 8) DryRun pozice pokud existuje.
        var position = await db.Positions
            .FirstOrDefaultAsync(p => p.Mint == mint, ct);

        // 9) Top buyers — z token_trades aggregate by trader, JOIN s SmartWallet + Performance.
        var since = DateTime.UtcNow.AddHours(-24);
        var buyersAgg = await db.TokenTrades
            .Where(t => t.Mint == mint && t.TxType == "buy" && t.ReceivedAtUtc >= since)
            .GroupBy(t => t.TraderPublicKey)
            .Select(g => new
            {
                Address = g.Key,
                TotalSol = g.Sum(t => t.SolAmount),
                TradeCount = g.Count(),
                FirstBuyAtUtc = g.Min(t => t.ReceivedAtUtc)
            })
            .OrderByDescending(x => x.TotalSol)
            .Take(20)
            .ToListAsync(ct);

        var buyerAddresses = buyersAgg.Select(b => b.Address).ToList();
        var smartMap = await db.SmartWallets
            .Where(w => buyerAddresses.Contains(w.Address))
            .ToDictionaryAsync(w => w.Address, w => w, ct);
        var perfMap = await db.WalletPerformances
            .Where(w => buyerAddresses.Contains(w.Address))
            .ToDictionaryAsync(w => w.Address, w => w, ct);

        var topBuyers = buyersAgg.Select(b => new TokenBuyerInfo
        {
            Address = b.Address,
            TotalSolBought = b.TotalSol,
            TradeCount = b.TradeCount,
            FirstBuyAtUtc = b.FirstBuyAtUtc,
            Category = smartMap.TryGetValue(b.Address, out var sw) ? sw.Category : 0,
            PerformanceScore = perfMap.TryGetValue(b.Address, out var perf) ? perf.PerformanceScore : 0,
            WinRate = perf?.WinRate ?? 0m,
            Reputation = sw?.Reputation ?? 0
        }).ToList();

        // 10) Top holders — latest V3 snapshot.
        var latestSnapshotTime = await db.TokenHolderSnapshots
            .Where(h => h.Mint == mint)
            .OrderByDescending(h => h.SnapshotAtUtc)
            .Select(h => h.SnapshotAtUtc)
            .FirstOrDefaultAsync(ct);

        var topHolders = new List<TokenHolderInfo>();
        if (latestSnapshotTime != default)
        {
            var holders = await db.TokenHolderSnapshots
                .Where(h => h.Mint == mint && h.SnapshotAtUtc == latestSnapshotTime)
                .OrderBy(h => h.Rank)
                .Take(20)
                .ToListAsync(ct);

            var holderAddresses = holders.Select(h => h.OwnerAddress).ToList();
            var holderSmartMap = await db.SmartWallets
                .Where(w => holderAddresses.Contains(w.Address))
                .ToDictionaryAsync(w => w.Address, w => w.Category, ct);

            topHolders = holders.Select(h => new TokenHolderInfo
            {
                Rank = h.Rank,
                OwnerAddress = h.OwnerAddress,
                UiAmount = h.UiAmount,
                PercentOfSupply = h.PercentOfSupply,
                HolderCategory = h.HolderCategory,
                IsDeveloper = h.IsDeveloperWallet,
                IsBondingCurve = h.IsBondingCurve,
                SmartCategory = holderSmartMap.GetValueOrDefault(h.OwnerAddress, 0)
            }).ToList();
        }

        return new TokenDetailsDto
        {
            Token = token,
            ScoreHistory = scoreHistory,
            Events = events.OrderByDescending(e => e.OccurredAtUtc).ToList(),
            Decision = decisionDto,
            V1 = v1,
            V2 = v2,
            V3 = v3,
            V4 = v4Latest,
            V5 = v5,
            V6 = v6,
            NarrativeState = narrativeState,
            Position = position,
            V4PumpOutcomes = outcomes?.Pump ?? 0,
            V4DumpOutcomes = outcomes?.Dump ?? 0,
            ClusterMembersBought = profile?.ClusterMembersBought ?? 0,
            SimilarTokensCount = profile?.SimilarTokensCount ?? 0,
            SimilarPumpedTokensCount = profile?.SimilarPumpedTokensCount ?? 0,
            TopBuyers = topBuyers,
            TopHolders = topHolders
        };
    }

    private static string ShortAddress(string addr) =>
        addr.Length > 14 ? $"{addr[..6]}…{addr[^4..]}" : addr;

    private static TokenDto MapToken(EventRow ev, V1SecurityCheckEntity? v1, TokenProfileEntity? profile, bool isTracked, DateTime now)
    {
        var stage = DeriveStage(v1, profile, isTracked, now);
        var action = DeriveAction(v1, profile);
        var rejectReason = DeriveRejectReason(v1);
        var trend = DeriveTrend(profile);
        var multiplier = profile?.NarrativeMultiplier ?? 1.0m;
        var narrative = profile != null ? (Narrative)profile.NarrativeCategory : Narrative.None;

        return new TokenDto
        {
            Id = MintToGuid(ev.Mint),
            Address = ev.Mint,
            Ticker = string.IsNullOrEmpty(ev.Symbol) ? "?" : ev.Symbol,
            Name = ev.Name ?? "",
            CreatorWallet = ev.Creator ?? "",
            CreatedAtUtc = new DateTimeOffset(DateTime.SpecifyKind(ev.ReceivedAtUtc, DateTimeKind.Utc)),
            Stage = stage,
            Action = action,
            RejectReason = rejectReason,
            Narrative = narrative,
            CurrentScore = profile != null && profile.FinalScore > 0
                ? profile.FinalScore / 10.0
                : (double?)null,
            Trend = trend,
            DevWalletScore = profile?.V2Score ?? 0,
            HolderScore = profile?.V3Score ?? 0,
            VelocityScore = profile?.V4Score ?? 0,
            SmartMoneyScore = profile?.V5Score ?? 0,
            SocialScore = profile?.V6Score ?? 0,
            NarrativeMultiplier = (double)multiplier
        };
    }

    private static PipelineStage DeriveStage(V1SecurityCheckEntity? v1, TokenProfileEntity? profile, bool isTracked, DateTime now)
    {
        // Žádný V1 check ještě → Firehose (čekáme).
        if (v1 == null)
            return PipelineStage.Firehose;
        // V1 fail → Dropped (security gate).
        if (!v1.PassedV1)
            return PipelineStage.Dropped;
        // V1 pass + Skip status: zůstane lingering v Analysis 1 min (červený), pak Eliminated.
        if (profile != null && profile.Status == (int)TokenProfileStatus.Skip)
        {
            var ageSinceSkip = now - profile.LastUpdatedAtUtc;
            return ageSinceSkip <= SkipLingerWindow
                ? PipelineStage.Analysis
                : PipelineStage.Eliminated;
        }
        // V1 pass + tracked v V4 LRU pool → Analysis (continuous monitoring).
        if (isTracked || profile != null)
            return PipelineStage.Analysis;
        // V1 pass, ne tracked yet → QuickFilter (mezi V1 PASS a V4 subscribe).
        return PipelineStage.QuickFilter;
    }

    private static DecisionAction DeriveAction(V1SecurityCheckEntity? v1, TokenProfileEntity? profile)
    {
        if (v1 == null) return DecisionAction.Pending;
        if (!v1.PassedV1) return DecisionAction.Disqualified;
        if (profile == null) return DecisionAction.Analyzing;
        return profile.Status switch
        {
            2 when profile.FinalScore >= 100 => DecisionAction.StrongBuy,
            2 => DecisionAction.Buy,
            1 => DecisionAction.Watch,
            _ => DecisionAction.Skip
        };
    }

    private static RejectReason DeriveRejectReason(V1SecurityCheckEntity? v1)
    {
        if (v1 == null || v1.PassedV1) return RejectReason.None;
        var f = (V1FailReason)v1.FailReasons;
        // Priorita: hard security flags > rpc unavailable > other.
        if (f.HasFlag(V1FailReason.MintAuthorityActive)) return RejectReason.MintAuthorityNotRevoked;
        if (f.HasFlag(V1FailReason.FreezeAuthorityActive)) return RejectReason.FreezeAuthorityNotRevoked;
        if (f.HasFlag(V1FailReason.TransferHookActive)) return RejectReason.Honeypot;
        if (f.HasFlag(V1FailReason.TransferFeeActive)) return RejectReason.Honeypot;
        if (f.HasFlag(V1FailReason.NonTransferableActive)) return RejectReason.Honeypot;
        if (f.HasFlag(V1FailReason.PermanentDelegateActive)) return RejectReason.Honeypot;
        if (f.HasFlag(V1FailReason.MintCloseAuthorityActive)) return RejectReason.Honeypot;
        if (f.HasFlag(V1FailReason.DefaultFrozenStateActive)) return RejectReason.Honeypot;
        if (f.HasFlag(V1FailReason.BondingCurveComplete)) return RejectReason.StagnantLiquidity;
        if (f.HasFlag(V1FailReason.MintRpcUnavailable) || f.HasFlag(V1FailReason.BondingCurveRpcUnavailable))
            return RejectReason.RpcUnavailable;
        if (f.HasFlag(V1FailReason.MintLayoutInvalid) || f.HasFlag(V1FailReason.BondingCurveInvalid))
            return RejectReason.InvalidLayout;
        if (f.HasFlag(V1FailReason.QueueOverflow)) return RejectReason.QueueOverflow;
        if (f.HasFlag(V1FailReason.Exception)) return RejectReason.Other;
        return RejectReason.Other;
    }

    private static ScoreTrend DeriveTrend(TokenProfileEntity? profile)
    {
        if (profile == null) return ScoreTrend.Unknown;
        // První agregace ještě bez předchozího score → Stable jako neutral default.
        if (profile.PreviousFinalScore == 0 && profile.FinalScore > 0) return ScoreTrend.Stable;
        var diff = profile.FinalScore - profile.PreviousFinalScore;
        if (diff > 5) return ScoreTrend.Rising;
        if (diff < -5) return ScoreTrend.Falling;
        return ScoreTrend.Stable;
    }

    /// <summary>Deterministic Guid z mint stringu (MD5 first 16 bytes) — stabilní pro UI routing.</summary>
    private static Guid MintToGuid(string mint)
    {
        var hash = MD5.HashData(Encoding.UTF8.GetBytes(mint));
        return new Guid(hash);
    }

    private sealed record EventRow(string Mint, string Symbol, string Name, string Creator, DateTime ReceivedAtUtc);
}
