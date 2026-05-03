using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Domain.Enums;
using System.Collections.Concurrent;

namespace OptimalyTrading.Infrastructure.Mock;

public sealed class MockPipelineDataService : BackgroundService, IPipelineDataService
{
    private readonly ConcurrentDictionary<Guid, MockTokenState> _tokens = new();
    private readonly ConcurrentDictionary<Guid, MockPositionState> _positions = new();
    private readonly ConcurrentDictionary<Guid, List<ScoreSnapshotDto>> _scoreHistory = new();
    private readonly ConcurrentDictionary<Guid, List<PipelineEventDto>> _events = new();
    private readonly List<DecisionRecordDto> _decisions = new();
    private readonly Random _rand = new(42);
    private readonly ILogger<MockPipelineDataService> _logger;

    private int _totalDetectedToday = 50;
    private int _rejectedTotal = 38;
    private int _passedTotal = 12;
    private int _boughtToday = 4;
    private decimal _todayPnL = 84.50m;

    public event Action? OnPipelineUpdated;

    public MockPipelineDataService(ILogger<MockPipelineDataService> logger)
    {
        _logger = logger;
        SeedInitialState();
        SeedDecisionHistory();
    }

    public IReadOnlyList<DecisionRecordDto> GetDecisionHistory()
    {
        lock (_decisions)
        {
            return _decisions.OrderByDescending(d => d.DecisionAtUtc).ToList();
        }
    }

    public IReadOnlyList<TokenDto> GetTokensInStage(PipelineStage stage)
    {
        return _tokens.Values
            .Where(t => t.Token.Stage == stage)
            .OrderByDescending(t => t.Token.CreatedAtUtc)
            .Select(t => t.Token)
            .ToList();
    }

    public IReadOnlyList<TokenDto> GetAllPipelineTokens()
    {
        return _tokens.Values
            .OrderByDescending(t => t.Token.CreatedAtUtc)
            .Select(t => t.Token)
            .ToList();
    }

    public TokenDto? GetTokenById(Guid id) =>
        _tokens.TryGetValue(id, out var s) ? s.Token : null;

    public IReadOnlyList<ScoreSnapshotDto> GetScoreHistory(Guid tokenId) =>
        _scoreHistory.TryGetValue(tokenId, out var hist) ? hist : Array.Empty<ScoreSnapshotDto>();

    public IReadOnlyList<PipelineEventDto> GetEvents(Guid tokenId) =>
        _events.TryGetValue(tokenId, out var ev)
            ? ev.OrderByDescending(e => e.OccurredAtUtc).ToList()
            : Array.Empty<PipelineEventDto>();

    public IReadOnlyList<PositionDto> GetActivePositions() =>
        _positions.Values
            .Where(p => p.Position.IsOpen)
            .OrderByDescending(p => p.Position.BoughtAtUtc)
            .Select(p => p.Position)
            .ToList();

    public IReadOnlyList<PositionDto> GetClosedPositions() =>
        _positions.Values
            .Where(p => !p.Position.IsOpen)
            .OrderByDescending(p => p.Position.ClosedAtUtc)
            .Select(p => p.Position)
            .ToList();

    public PositionDto? GetPositionById(Guid id) =>
        _positions.TryGetValue(id, out var s) ? s.Position : null;

    public PipelineStatsDto GetStats()
    {
        var firehoseRecent = _tokens.Values
            .Count(t => (DateTimeOffset.UtcNow - t.Token.CreatedAtUtc).TotalSeconds <= 60);
        var inAnalysis = _tokens.Values.Count(t => t.Token.Stage == PipelineStage.Analysis);
        var active = _positions.Values.Count(p => p.Position.IsOpen);
        var profitable = _positions.Values.Count(p => p.Position.TotalProfit > 0);
        var loss = _positions.Values.Count(p => p.Position.TotalProfit < 0);

        return new PipelineStatsDto
        {
            TotalDetectedToday = _totalDetectedToday,
            FirehoseLast60s = firehoseRecent,
            InAnalysisNow = inAnalysis,
            AnalysisCapacity = 50,
            RejectedTotal = _rejectedTotal,
            PassedTotal = _passedTotal,
            BoughtToday = _boughtToday,
            ActivePositions = active,
            TodayPnLUsd = _todayPnL,
            ProfitableTrades = profitable,
            LossTrades = loss,
            RejectionBreakdown = new Dictionary<RejectReason, int>
            {
                [RejectReason.Honeypot] = 14,
                [RejectReason.MintAuthorityNotRevoked] = 11,
                [RejectReason.BundlingDetected] = 6,
                [RejectReason.SingleFunderConcentration] = 4,
                [RejectReason.SerialRugger] = 2,
                [RejectReason.SybilPattern] = 1
            }
        };
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("MockPipelineDataService started");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                Tick();
                OnPipelineUpdated?.Invoke();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Tick error");
            }

            await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
        }
    }

    private void Tick()
    {
        // Promote each token through pipeline based on age
        foreach (var state in _tokens.Values.ToList())
        {
            PromoteToken(state);
        }

        // Update active positions (price simulation)
        foreach (var p in _positions.Values.Where(p => p.Position.IsOpen).ToList())
        {
            UpdatePosition(p);
        }

        // Spawn new firehose token
        if (_rand.NextDouble() < 0.7)
        {
            SpawnNewToken();
        }

        // Garbage collect dropped/old tokens
        var toRemove = _tokens.Values
            .Where(s => s.Token.Stage == PipelineStage.Dropped &&
                        (DateTimeOffset.UtcNow - s.Token.CreatedAtUtc).TotalMinutes > 5)
            .Take(5)
            .Select(s => s.Token.Id)
            .ToList();
        foreach (var id in toRemove) _tokens.TryRemove(id, out _);
    }

    private void PromoteToken(MockTokenState state)
    {
        var token = state.Token;
        var ageSec = (DateTimeOffset.UtcNow - token.CreatedAtUtc).TotalSeconds;

        switch (token.Stage)
        {
            case PipelineStage.Firehose when ageSec >= 1:
                MoveToQuickFilter(state);
                break;
            case PipelineStage.QuickFilter when ageSec >= 3:
                ResolveQuickFilter(state);
                break;
            case PipelineStage.Analysis:
                EvolveAnalysis(state);
                if (ageSec >= 180 || (state.Token.CurrentScore ?? 0) >= 12) MoveToDecision(state);
                break;
            case PipelineStage.Decision:
                ApplyDecision(state);
                break;
            case PipelineStage.Execution:
                CompleteExecution(state);
                break;
        }
    }

    private void MoveToQuickFilter(MockTokenState s)
    {
        Update(s, t => t with { Stage = PipelineStage.QuickFilter, Action = DecisionAction.Analyzing });
        AddEvent(s.Token.Id, "filter", "Bezpečnostní kontrola spuštěna (mint, freeze, honeypot)");
    }

    private void ResolveQuickFilter(MockTokenState s)
    {
        var passes = _rand.NextDouble() < 0.20;
        if (!passes)
        {
            var reason = (RejectReason)_rand.Next(1, 5);
            Update(s, t => t with { Stage = PipelineStage.Dropped, Action = DecisionAction.Disqualified, RejectReason = reason });
            AddEvent(s.Token.Id, "reject", $"Vyřazen: {ReasonLabel(reason)}");
            _rejectedTotal++;
        }
        else
        {
            Update(s, t => t with { Stage = PipelineStage.Analysis });
            AddEvent(s.Token.Id, "pass", "Prošel bezpečnostním filtrem");
            _passedTotal++;
        }
    }

    private void EvolveAnalysis(MockTokenState s)
    {
        var token = s.Token;
        var ageSec = (int)(DateTimeOffset.UtcNow - token.CreatedAtUtc).TotalSeconds;

        // Each layer 0-10 (peaks at certain age, scaled by token quality seed)
        var newDev = ScaleScore10(token.DevWalletScore, ageSec, 30, s.SeedQuality);
        var newHolder = ScaleScore10(token.HolderScore, ageSec, 45, s.SeedQuality);
        var newVel = ScaleScore10(token.VelocityScore, ageSec, 60, s.SeedQuality);
        var newSmart = ScaleScore10(token.SmartMoneyScore, ageSec, 90, s.SeedQuality);
        var newSocial = ScaleScore10(token.SocialScore, ageSec, 150, s.SeedQuality);

        var multiplier = ResolveNarrativeMultiplier(token.Narrative, s.SeedQuality);
        // Weighted subtotal 0-10
        var subtotal = 0.25 * newDev + 0.25 * newHolder + 0.20 * newVel + 0.20 * newSmart + 0.10 * newSocial;
        // Final score 0-15 (subtotal × multiplier)
        var score = Math.Round(subtotal * multiplier, 2);

        var prev = token.CurrentScore ?? 0;
        var trend = score > prev + 0.3 ? ScoreTrend.Rising
            : score < prev - 0.3 ? ScoreTrend.Falling
            : ScoreTrend.Stable;

        Update(s, t => t with
        {
            DevWalletScore = newDev,
            HolderScore = newHolder,
            VelocityScore = newVel,
            SmartMoneyScore = newSmart,
            SocialScore = newSocial,
            NarrativeMultiplier = multiplier,
            CurrentScore = score,
            Trend = trend,
            Action = DecideAction(score)
        });

        var snapshot = new ScoreSnapshotDto
        {
            CapturedAtUtc = DateTimeOffset.UtcNow,
            AgeSeconds = ageSec,
            Score = score,
            DevWalletScore = newDev,
            HolderScore = newHolder,
            VelocityScore = newVel,
            SmartMoneyScore = newSmart,
            SocialScore = newSocial,
            NarrativeMultiplier = multiplier
        };
        _scoreHistory.AddOrUpdate(token.Id,
            _ => new List<ScoreSnapshotDto> { snapshot },
            (_, list) => { list.Add(snapshot); return list; });

        if (ageSec is 30 or 60 or 90 or 120 && _rand.NextDouble() < 0.5)
        {
            AddEvent(token.Id, "analysis", $"Skóre {score:0.0}/15 (T+{ageSec}s)");
        }
        if (newSmart >= 9 && token.SmartMoneyScore < 9)
        {
            AddEvent(token.Id, "smart", "🔥 Cluster signal: 3+ smart money kupují");
        }
    }

    private void MoveToDecision(MockTokenState s)
    {
        var score = s.Token.CurrentScore ?? 0;
        var stage = score >= 7.5 ? PipelineStage.Decision : PipelineStage.Dropped;
        var action = DecideAction(score);
        Update(s, t => t with { Stage = stage, Action = action });

        if (stage == PipelineStage.Dropped)
        {
            AddEvent(s.Token.Id, "reject", $"Vyřazen: skóre {score:0.0}/15 pod prahem");
            _rejectedTotal++;
        }
        else
        {
            AddEvent(s.Token.Id, "decide", $"Rozhodnutí: {ActionLabel(action)} (skóre {score:0.0}/15)");
        }
    }

    private void ApplyDecision(MockTokenState s)
    {
        if (s.Token.Action is DecisionAction.StrongBuy or DecisionAction.Buy)
        {
            Update(s, t => t with { Stage = PipelineStage.Execution, Action = DecisionAction.Executing });
            AddEvent(s.Token.Id, "exec", "Vykonávám nákup přes Photon...");
        }
        else
        {
            Update(s, t => t with { Stage = PipelineStage.Dropped });
        }
    }

    private void CompleteExecution(MockTokenState s)
    {
        Update(s, t => t with { Stage = PipelineStage.ActivePosition, Action = DecisionAction.Bought });
        AddEvent(s.Token.Id, "buy", $"Nakoupeno 0.05 SOL @ ${0.0001m * (decimal)_rand.NextDouble() + 0.00005m}");
        _boughtToday++;

        var entry = (decimal)(0.0001 * _rand.NextDouble() + 0.00005);
        var pos = new PositionDto
        {
            Id = Guid.NewGuid(),
            TokenId = s.Token.Id,
            Ticker = s.Token.Ticker,
            BoughtAtUtc = DateTimeOffset.UtcNow,
            InvestedUsd = 7.50m,
            EntryPriceUsd = entry,
            CurrentPriceUsd = entry,
            SmartMoneyOriginalCount = 3
        };
        _positions[pos.Id] = new MockPositionState(pos, entry);
    }

    private void UpdatePosition(MockPositionState ps)
    {
        var pos = ps.Position;
        var change = (decimal)((_rand.NextDouble() - 0.42) * 0.18);
        var newPrice = Math.Max(pos.EntryPriceUsd * 0.05m, pos.CurrentPriceUsd * (1 + change));
        var multiplier = newPrice / pos.EntryPriceUsd;

        var realized = pos.RealizedProfitUsd;
        var unrealized = (newPrice - pos.EntryPriceUsd) * (pos.InvestedUsd / pos.EntryPriceUsd);
        var tp1 = pos.TakeProfit1Hit;
        var tp2 = pos.TakeProfit2Hit;
        var tp3 = pos.TakeProfit3Hit;
        var sl = pos.StopLossHit;

        if (!tp1 && multiplier >= 5m)
        {
            tp1 = true;
            realized += pos.InvestedUsd * 2.5m; // 50% × 5×
        }
        if (!tp2 && multiplier >= 10m)
        {
            tp2 = true;
            realized += pos.InvestedUsd * 1.875m;
        }
        if (!tp3 && multiplier >= 50m)
        {
            tp3 = true;
            realized += pos.InvestedUsd * 11.25m;
        }
        if (!sl && multiplier <= 0.5m)
        {
            sl = true;
            realized -= pos.InvestedUsd * 0.5m;
        }

        var smartExited = Math.Min(pos.SmartMoneyOriginalCount, pos.SmartMoneyExitedCount + (_rand.NextDouble() < 0.05 ? 1 : 0));

        var closed = sl || tp3 ? DateTimeOffset.UtcNow : pos.ClosedAtUtc;

        var updated = pos with
        {
            CurrentPriceUsd = newPrice,
            UnrealizedProfitUsd = closed.HasValue ? 0 : unrealized,
            RealizedProfitUsd = realized,
            TakeProfit1Hit = tp1,
            TakeProfit2Hit = tp2,
            TakeProfit3Hit = tp3,
            StopLossHit = sl,
            SmartMoneyExitedCount = smartExited,
            ClosedAtUtc = closed
        };
        _positions[pos.Id] = ps with { Position = updated };
    }

    private void SpawnNewToken()
    {
        var ticker = MockData.PickTicker(_rand);
        var name = MockData.PickName(_rand);
        var creator = $"{RandomBase58(7)}...{RandomBase58(4)}";
        var address = RandomBase58(44);
        var quality = _rand.NextDouble();
        var narrative = (Narrative)_rand.Next(1, Enum.GetValues<Narrative>().Length);

        var token = new TokenDto
        {
            Id = Guid.NewGuid(),
            Address = address,
            Ticker = ticker,
            Name = name,
            CreatorWallet = creator,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            Stage = PipelineStage.Firehose,
            Action = DecisionAction.Pending,
            Narrative = narrative
        };
        var state = new MockTokenState(token, quality);
        _tokens[token.Id] = state;
        _totalDetectedToday++;
        AddEvent(token.Id, "create", $"Token vytvořen creatorem {creator}");
    }

    private void Update(MockTokenState s, Func<TokenDto, TokenDto> modifier)
    {
        var newToken = modifier(s.Token);
        _tokens[s.Token.Id] = s with { Token = newToken };
    }

    /// <summary>Vrátí 0-10 podle věku tokenu a kvality seedu.</summary>
    private static int ScaleScore10(int current, int ageSec, int peakAge, double quality)
    {
        if (ageSec < peakAge / 4) return 0;
        var progress = Math.Min(1.0, (double)ageSec / peakAge);
        var target = (int)Math.Round(10 * progress * quality);
        return Math.Max(current, Math.Min(10, target));
    }

    private static double ResolveNarrativeMultiplier(Narrative n, double quality) =>
        n switch
        {
            Narrative.FrogMemes => 1.5,
            Narrative.AiAgents => 1.3,
            Narrative.DogMemes => 1.0,
            Narrative.IpCharacters => 1.1,
            Narrative.Politics => 0.85,
            Narrative.GamingTokens => 1.2,
            _ => quality > 0.6 ? 1.0 : 0.85
        };

    /// <summary>Rozhoduje akci podle finálního score 0-15.</summary>
    private static DecisionAction DecideAction(double score) =>
        score switch
        {
            >= 10 => DecisionAction.StrongBuy,
            >= 7.5 => DecisionAction.Buy,
            >= 5 => DecisionAction.Watch,
            _ => DecisionAction.Skip
        };

    private static string ActionLabel(DecisionAction a) =>
        a switch
        {
            DecisionAction.StrongBuy => "STRONG BUY",
            DecisionAction.Buy => "BUY",
            DecisionAction.Watch => "WATCH",
            DecisionAction.Skip => "SKIP",
            DecisionAction.Bought => "Nakoupeno",
            DecisionAction.Executing => "Provádí se",
            DecisionAction.Disqualified => "Vyřazeno",
            DecisionAction.Analyzing => "Analyzuji",
            _ => "Čeká"
        };

    private static string ReasonLabel(RejectReason r) =>
        r switch
        {
            RejectReason.MintAuthorityNotRevoked => "Mint authority nezrušeno",
            RejectReason.FreezeAuthorityNotRevoked => "Freeze authority nezrušeno",
            RejectReason.Honeypot => "Honeypot detekce",
            RejectReason.UnlockedLiquidity => "Likvidita nezamčená",
            RejectReason.SerialRugger => "Serial rugger",
            RejectReason.DevDumping => "Dev wallet prodává",
            RejectReason.BundlingDetected => "Bundling detekován",
            RejectReason.SingleFunderConcentration => "Jeden funder",
            RejectReason.SybilPattern => "Sybil pattern",
            RejectReason.LowQualitySignals => "Nízké skóre",
            RejectReason.StagnantLiquidity => "Stagnující likvidita",
            _ => "Jiný"
        };

    private void AddEvent(Guid tokenId, string category, string description)
    {
        var ev = new PipelineEventDto
        {
            OccurredAtUtc = DateTimeOffset.UtcNow,
            Category = category,
            Description = description
        };
        _events.AddOrUpdate(tokenId,
            _ => new List<PipelineEventDto> { ev },
            (_, list) => { list.Add(ev); return list; });
    }

    private string RandomBase58(int len)
    {
        const string chars = "123456789ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnopqrstuvwxyz";
        return new string(Enumerable.Range(0, len).Select(_ => chars[_rand.Next(chars.Length)]).ToArray());
    }

    private void SeedInitialState()
    {
        // Pre-populate active positions
        var positions = new[]
        {
            ("MOONX", 0.0001m, 0.0005m, 5m, 22.50m, true, false, false, 1),
            ("ROCKET", 0.00008m, 0.00024m, 3m, 15.00m, false, false, false, 0),
            ("FROGY", 0.00012m, 0.00010m, 0.83m, -1.50m, false, false, false, 0),
            ("PEPE2", 0.00015m, 0.00045m, 3m, 14.10m, false, false, false, 1),
            ("CATX", 0.00020m, 0.00080m, 4m, 22.20m, false, false, false, 0),
            ("DOGEX", 0.00009m, 0.00022m, 2.4m, 11.00m, false, false, false, 0),
            ("WIF2", 0.00050m, 0.00150m, 3m, 14.90m, false, false, false, 1),
            ("BONK3", 0.00007m, 0.00012m, 1.7m, 5.30m, false, false, false, 0)
        };

        foreach (var (ticker, entry, current, _, profit, tp1, tp2, tp3, exited) in positions)
        {
            var pos = new PositionDto
            {
                Id = Guid.NewGuid(),
                TokenId = Guid.NewGuid(),
                Ticker = ticker,
                BoughtAtUtc = DateTimeOffset.UtcNow.AddMinutes(-_rand.Next(15, 180)),
                InvestedUsd = 7.50m,
                EntryPriceUsd = entry,
                CurrentPriceUsd = current,
                RealizedProfitUsd = tp1 ? 25m : 0m,
                UnrealizedProfitUsd = tp1 ? profit - 25m : profit,
                TakeProfit1Hit = tp1,
                TakeProfit2Hit = tp2,
                TakeProfit3Hit = tp3,
                SmartMoneyOriginalCount = 3,
                SmartMoneyExitedCount = exited
            };
            _positions[pos.Id] = new MockPositionState(pos, entry);
        }

        // Pre-populate analysis pipeline with mid-flight tokens
        for (int i = 0; i < 18; i++)
        {
            var ticker = MockData.PickTicker(_rand);
            var stage = i switch
            {
                < 4 => PipelineStage.Firehose,
                < 7 => PipelineStage.QuickFilter,
                < 14 => PipelineStage.Analysis,
                < 16 => PipelineStage.Decision,
                _ => PipelineStage.Execution
            };
            var ageSec = stage switch
            {
                PipelineStage.Firehose => _rand.Next(0, 1),
                PipelineStage.QuickFilter => _rand.Next(2, 4),
                PipelineStage.Analysis => _rand.Next(15, 175),
                PipelineStage.Decision => _rand.Next(180, 220),
                _ => _rand.Next(220, 240)
            };
            var quality = _rand.NextDouble();
            var token = new TokenDto
            {
                Id = Guid.NewGuid(),
                Address = RandomBase58(44),
                Ticker = ticker,
                Name = MockData.PickName(_rand),
                CreatorWallet = $"{RandomBase58(7)}...{RandomBase58(4)}",
                CreatedAtUtc = DateTimeOffset.UtcNow.AddSeconds(-ageSec),
                Stage = stage,
                Action = stage == PipelineStage.Firehose ? DecisionAction.Pending : DecisionAction.Analyzing,
                Narrative = (Narrative)_rand.Next(1, 8)
            };
            _tokens[token.Id] = new MockTokenState(token, quality);
        }
    }

    /// <summary>Generuje ~80 fake historických rozhodnutí za dnes — mix BUY/SKIP/WATCH s různými outcomes.</summary>
    private void SeedDecisionHistory()
    {
        // Distribuce výsledků (realistická):
        // 60% SKIP správně (token umřel)
        // 10% MISSED GEM (skipnuli ale udělalo 10×+) — false negative
        // 15% Correct BUY (koupili a vydělali)
        // 8% Failed BUY (koupili a prohráli) — false positive
        // 7% WATCH/Pending

        for (int i = 0; i < 80; i++)
        {
            var category = _rand.NextDouble();
            DecisionAction decision;
            DecisionRating rating;
            decimal peakMulti;
            decimal? ourPnL = null;
            decimal? ourExit = null;
            int devW, holderW, velW, smartW, socialW;
            double seedQuality;

            if (category < 0.60)
            {
                // CorrectSkip — nízké skóre, token umřel
                decision = DecisionAction.Skip;
                rating = DecisionRating.CorrectSkip;
                peakMulti = (decimal)(0.3 + _rand.NextDouble() * 1.5); // 0.3× - 1.8×
                seedQuality = 0.2 + _rand.NextDouble() * 0.3; // low quality
            }
            else if (category < 0.70)
            {
                // MISSED GEM — skipnuli ale udělalo 10-100×
                decision = _rand.NextDouble() < 0.6 ? DecisionAction.Skip : DecisionAction.Watch;
                rating = DecisionRating.MissedGem;
                peakMulti = (decimal)(10 + _rand.NextDouble() * 90); // 10× - 100×
                seedQuality = 0.4 + _rand.NextDouble() * 0.2; // mid quality (proto skipnuli, ale realita ukázala že byl OK)
            }
            else if (category < 0.85)
            {
                // CorrectBuy — koupili a vydělali (TP1+)
                decision = _rand.NextDouble() < 0.7 ? DecisionAction.Buy : DecisionAction.StrongBuy;
                rating = DecisionRating.CorrectBuy;
                peakMulti = (decimal)(2 + _rand.NextDouble() * 50); // 2× - 50×
                ourExit = peakMulti * (decimal)(0.5 + _rand.NextDouble() * 0.4); // sold at 50-90% of peak
                ourPnL = (ourExit.Value - 1m) * 7.50m; // invested $7.50
                seedQuality = 0.7 + _rand.NextDouble() * 0.3;
            }
            else if (category < 0.93)
            {
                // FailedBuy — koupili ale ztráta (SL nebo malý zisk)
                decision = DecisionAction.Buy;
                rating = DecisionRating.FailedBuy;
                peakMulti = (decimal)(0.4 + _rand.NextDouble() * 1.4); // 0.4× - 1.8×
                ourExit = peakMulti;
                ourPnL = (ourExit.Value - 1m) * 7.50m;
                seedQuality = 0.55 + _rand.NextDouble() * 0.2;
            }
            else
            {
                // Watch / Disqualified
                decision = _rand.NextDouble() < 0.5 ? DecisionAction.Watch : DecisionAction.Disqualified;
                rating = DecisionRating.Pending;
                peakMulti = (decimal)(0.5 + _rand.NextDouble() * 5);
                seedQuality = 0.3 + _rand.NextDouble() * 0.4;
            }

            // Generuj score values 0-10 podle quality (v moment rozhodnutí)
            devW = (int)Math.Round(seedQuality * 10);
            holderW = (int)Math.Round((seedQuality + (_rand.NextDouble() - 0.5) * 0.3) * 10);
            velW = (int)Math.Round((seedQuality + (_rand.NextDouble() - 0.5) * 0.4) * 10);
            smartW = rating == DecisionRating.MissedGem
                ? (int)Math.Round((seedQuality + (_rand.NextDouble() * 0.2)) * 10) // missed had decent smart but we didn't catch
                : (int)Math.Round(seedQuality * 10);
            socialW = (int)Math.Round((seedQuality + (_rand.NextDouble() - 0.5) * 0.5) * 10);

            devW = Math.Clamp(devW, 0, 10);
            holderW = Math.Clamp(holderW, 0, 10);
            velW = Math.Clamp(velW, 0, 10);
            smartW = Math.Clamp(smartW, 0, 10);
            socialW = Math.Clamp(socialW, 0, 10);

            var narrative = (Narrative)_rand.Next(1, Enum.GetValues<Narrative>().Length);
            var multi = ResolveNarrativeMultiplier(narrative, seedQuality);
            var subtotal = 0.25 * devW + 0.25 * holderW + 0.20 * velW + 0.20 * smartW + 0.10 * socialW;
            var finalScore = Math.Round(subtotal * multi, 2);

            var minutesAgo = i * 8 + _rand.Next(1, 7); // spread 0-12h zpět
            var detectedAt = DateTimeOffset.UtcNow.AddMinutes(-minutesAgo - 3);
            var decisionAt = DateTimeOffset.UtcNow.AddMinutes(-minutesAgo);
            var peakAt = decisionAt.AddMinutes(_rand.Next(5, 240));

            var rejectReason = decision == DecisionAction.Disqualified
                ? (RejectReason)_rand.Next(1, 9)
                : RejectReason.None;

            var record = new DecisionRecordDto
            {
                Id = Guid.NewGuid(),
                Ticker = MockData.PickTicker(_rand),
                Address = RandomBase58(44),
                CreatorWallet = $"{RandomBase58(7)}...{RandomBase58(4)}",
                Narrative = narrative,
                DetectedAtUtc = detectedAt,
                DecisionAtUtc = decisionAt,
                DevWalletScore = devW,
                HolderScore = holderW,
                VelocityScore = velW,
                SmartMoneyScore = smartW,
                SocialScore = socialW,
                NarrativeMultiplier = multi,
                FinalScore = finalScore,
                OurDecision = decision,
                RejectReason = rejectReason,
                OurInvestedUsd = ourPnL.HasValue ? 7.50m : null,
                OurPnlUsd = ourPnL,
                OurExitMultiplier = ourExit,
                PeakMultiplier = peakMulti,
                PeakAtUtc = peakAt,
                Rating = rating
            };
            _decisions.Add(record);
        }
    }

    private record MockTokenState(TokenDto Token, double SeedQuality);
    private record MockPositionState(PositionDto Position, decimal SeedPrice);
}

internal static class MockData
{
    private static readonly string[] Tickers =
    {
        "PEPE2", "MOONX", "CATX", "DOGEX", "ROCKET", "FROGY", "BONK3", "WIF2",
        "SHIB3", "FLOKI2", "POPCAT", "GOAT", "TRUMP2", "MEW", "MOG", "BRETT",
        "SLERF", "AI16Z", "VIRTUAL", "FARTCOIN", "PNUT", "TURBO", "JESUS"
    };

    private static readonly string[] Names =
    {
        "Super Doge", "Moon Cat", "Diamond Pepe", "Rocket Fuel", "Galaxy Frog",
        "Cyber Cat", "Quantum Dog", "Neural Bonk", "AI Whale", "Gigachad Token"
    };

    public static string PickTicker(Random r) => Tickers[r.Next(Tickers.Length)];
    public static string PickName(Random r) => Names[r.Next(Names.Length)];
}
