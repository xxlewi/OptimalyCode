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
    private const int RecentEventsLimit = 500;

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IV4SubscriptionManager _v4Sub;
    private readonly ILogger<RealPipelineDataService> _logger;

    private List<TokenDto> _allTokens = new();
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
            tokens.Add(MapToken(ev, v1, profile, tracked.Contains(ev.Mint)));
        }

        // 4) Stats agregace.
        var totalDetectedToday = await db.PumpPortalCreateEvents
            .CountAsync(e => e.ReceivedAtUtc >= since24h, ct);
        var firehoseLast60s = events.Count(e => (now - e.ReceivedAtUtc).TotalSeconds <= 60);
        var rejectedTotal = await db.V1SecurityChecks
            .CountAsync(c => c.CheckedAtUtc >= since24h && !c.PassedV1, ct);
        var passedTotal = await db.V1SecurityChecks
            .CountAsync(c => c.CheckedAtUtc >= since24h && c.PassedV1, ct);

        var stats = new PipelineStatsDto
        {
            TotalDetectedToday = totalDetectedToday,
            FirehoseLast60s = firehoseLast60s,
            InAnalysisNow = tracked.Count,
            AnalysisCapacity = _v4Sub.MaxCapacity,
            RejectedTotal = rejectedTotal,
            PassedTotal = passedTotal,
            BoughtToday = 0,
            ActivePositions = 0,
            TodayPnLUsd = 0m,
            ProfitableTrades = 0,
            LossTrades = 0,
            RejectionBreakdown = new Dictionary<RejectReason, int>()
        };

        // 5) Atomic swap snapshot + notify subscribers.
        Interlocked.Exchange(ref _allTokens, tokens);
        _stats = stats;
        OnPipelineUpdated?.Invoke();
    }

    public IReadOnlyList<TokenDto> GetTokensInStage(PipelineStage stage) =>
        _allTokens.Where(t => t.Stage == stage).ToList();

    public IReadOnlyList<TokenDto> GetAllPipelineTokens() => _allTokens;

    public TokenDto? GetTokenById(Guid id) => _allTokens.FirstOrDefault(t => t.Id == id);

    public IReadOnlyList<ScoreSnapshotDto> GetScoreHistory(Guid tokenId) =>
        Array.Empty<ScoreSnapshotDto>();

    public IReadOnlyList<PipelineEventDto> GetEvents(Guid tokenId) =>
        Array.Empty<PipelineEventDto>();

    public IReadOnlyList<PositionDto> GetActivePositions() => Array.Empty<PositionDto>();

    public IReadOnlyList<PositionDto> GetClosedPositions() => Array.Empty<PositionDto>();

    public PositionDto? GetPositionById(Guid id) => null;

    public IReadOnlyList<DecisionRecordDto> GetDecisionHistory() =>
        Array.Empty<DecisionRecordDto>();

    public PipelineStatsDto GetStats() => _stats;

    private static TokenDto MapToken(EventRow ev, V1SecurityCheckEntity? v1, TokenProfileEntity? profile, bool isTracked)
    {
        var stage = DeriveStage(v1, profile, isTracked, ev.ReceivedAtUtc);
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

    private static PipelineStage DeriveStage(V1SecurityCheckEntity? v1, TokenProfileEntity? profile, bool isTracked, DateTime receivedAt)
    {
        // Žádný V1 check ještě → Firehose (čekáme).
        if (v1 == null)
            return PipelineStage.Firehose;
        // V1 fail → Dropped.
        if (!v1.PassedV1)
            return PipelineStage.Dropped;
        // V1 pass + tracked v V4 LRU pool → Analysis (běží continuous monitoring).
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
