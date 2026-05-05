using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Application.Models;
using OptimalyTrading.Infrastructure.Persistence;

namespace OptimalyTrading.Infrastructure.Strategies;

/// <summary>
/// Phase 8.2 Smart Money Follow. Pozoruje broadcast tradů z <see cref="ITokenTradeStream"/>;
/// když ≥ <see cref="SmartMoneyFollowOptions.MinUniqueSmartBuyers"/> proven smart wallets
/// koupí stejný mint v okně <see cref="SmartMoneyFollowOptions.WindowSeconds"/> sekund,
/// emituje <see cref="TokenSignal"/> s confidence 80.
///
/// Smart wallets = ti s <c>PerformanceScore ≥ MinPerformanceScore</c> v <c>wallet_performances</c>.
/// Cache se refreshuje každých 5 min.
///
/// Idempotence: per-mint cooldown 10 min po publish — ať se nesdílí stejný mint víckrát při dlouhém clusteru.
/// </summary>
public sealed class SmartMoneyFollowStrategy : BackgroundService, IStrategy
{
    public string Name => "smart-follow";
    public string Description => "Sleduje top performers a koupí mint, kde 2+ z nich nakupují <30s.";
    public bool Enabled => _options.Enabled;

    private readonly ITokenTradeStream _stream;
    private readonly ITokenSignalBus _bus;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly SmartMoneyFollowOptions _options;
    private readonly ILogger<SmartMoneyFollowStrategy> _logger;

    private volatile HashSet<string> _smartWallets = new();
    private DateTime _smartWalletsLoadedAtUtc = DateTime.MinValue;

    private readonly ConcurrentDictionary<string, MintBuyWindow> _windows = new();
    private readonly ConcurrentDictionary<string, DateTime> _publishedAtUtc = new();

    public SmartMoneyFollowStrategy(
        ITokenTradeStream stream,
        ITokenSignalBus bus,
        IServiceScopeFactory scopeFactory,
        IOptions<SmartMoneyFollowOptions> options,
        ILogger<SmartMoneyFollowStrategy> logger)
    {
        _stream = stream;
        _bus = bus;
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    private sealed class MintBuyWindow
    {
        public readonly Lock Sync = new();
        public readonly List<(string Wallet, DateTime At, decimal MarketCapSol, string Symbol)> Buys = new();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("SmartMoneyFollowStrategy disabled (Strategies:SmartMoneyFollow:Enabled=false), skip");
            return;
        }

        _logger.LogInformation(
            "SmartMoneyFollowStrategy starting — minPerf={Perf}, minBuyers={Buyers}, window={Win}s, cooldown={Cd}s",
            _options.MinPerformanceScore, _options.MinUniqueSmartBuyers, _options.WindowSeconds, _options.CooldownSeconds);

        await RefreshSmartWalletsAsync(stoppingToken);

        try
        {
            await foreach (var trade in _stream.SubscribeAsync(stoppingToken))
            {
                if (stoppingToken.IsCancellationRequested) break;

                if (ShouldRefreshCache())
                {
                    await RefreshSmartWalletsAsync(stoppingToken);
                }

                try
                {
                    await ProcessTradeAsync(trade, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "SmartMoneyFollow trade processing failed: mint={Mint} wallet={Wallet}",
                        trade.Mint, trade.TraderPublicKey);
                }
            }
        }
        catch (OperationCanceledException) { /* shutdown */ }

        _logger.LogInformation("SmartMoneyFollowStrategy stopped");
    }

    private async Task ProcessTradeAsync(Domain.Entities.TokenTradeEntity trade, CancellationToken ct)
    {
        if (!string.Equals(trade.TxType, "buy", StringComparison.Ordinal)) return;
        if (string.IsNullOrEmpty(trade.TraderPublicKey)) return;
        if (!_smartWallets.Contains(trade.TraderPublicKey)) return;

        // Cooldown — pokud jsme pro tento mint už nedávno publish-li, ignoruj.
        if (_publishedAtUtc.TryGetValue(trade.Mint, out var lastPublishedAt))
        {
            if ((DateTime.UtcNow - lastPublishedAt).TotalSeconds < _options.CooldownSeconds) return;
        }

        var window = _windows.GetOrAdd(trade.Mint, _ => new MintBuyWindow());
        var threshold = TimeSpan.FromSeconds(_options.WindowSeconds);
        DateTime cutoff = trade.ReceivedAtUtc - threshold;
        int uniqueBuyersInWindow;
        List<string> buyersList;

        lock (window.Sync)
        {
            window.Buys.RemoveAll(b => b.At < cutoff);
            // Idempotence per (wallet, mint) v rámci okna — 1 wallet 5× ve 30s = stále 1.
            if (!window.Buys.Any(b => b.Wallet == trade.TraderPublicKey))
            {
                window.Buys.Add((trade.TraderPublicKey, trade.ReceivedAtUtc, trade.MarketCapSol, ""));
            }
            uniqueBuyersInWindow = window.Buys.Count;
            buyersList = window.Buys.Select(b => b.Wallet).ToList();
        }

        if (uniqueBuyersInWindow < _options.MinUniqueSmartBuyers) return;

        // Phase 8.7: post-pump filter (sdílený s Cluster) — refuse pokud token klesá od recent peak.
        bool nearPeak;
        using (var scope = _scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
            nearPeak = await PostPumpFilter.IsEntryNearRecentPeakAsync(db, trade.Mint, trade.MarketCapSol, ct);
        }
        if (!nearPeak)
        {
            _logger.LogInformation(
                "SmartMoneyFollow signal REJECT post-pump — mint={Mint} entryMC={Mc} (>{Drop:P0} pod recent peak)",
                trade.Mint, trade.MarketCapSol, PostPumpFilter.MaxAllowedDrawdownFromPeak);
            return;
        }

        // Atomic claim — TryAdd zabrání race v případě, že 2 trades v ms zaslouží publish.
        if (!_publishedAtUtc.TryAdd(trade.Mint, DateTime.UtcNow))
        {
            // Někdo jiný stihl publish v této ms — žádný double-emit.
            return;
        }

        var symbol = await ResolveSymbolAsync(trade.Mint, ct);
        var detectedAt = window.Buys.FirstOrDefault().At;
        if (detectedAt == default) detectedAt = trade.ReceivedAtUtc;

        var reason = $"smart-follow: {uniqueBuyersInWindow} smart wallets " +
                     $"({string.Join(", ", buyersList.Select(Truncate))}) bought in {_options.WindowSeconds}s";

        var signal = new TokenSignal
        {
            Mint = trade.Mint,
            Symbol = symbol,
            StrategyName = Name,
            Confidence = _options.Confidence,
            DetectedAtUtc = detectedAt,
            DecisionAtUtc = DateTime.UtcNow,
            MarketCapSolAtSignal = trade.MarketCapSol,
            Reason = reason
        };

        await _bus.PublishAsync(signal, ct);
        _logger.LogInformation(
            "SmartMoneyFollow signal — mint={Mint} buyers={Buyers} mc={Mc} conf={Conf}",
            trade.Mint, uniqueBuyersInWindow, trade.MarketCapSol, _options.Confidence);
    }

    private async Task<string> ResolveSymbolAsync(string mint, CancellationToken ct)
    {
        // Lehký lookup do TokenProfile — pokud existuje. Pokud ne (signal je rychlejší než pipeline),
        // empty string je akceptovatelný (DryRunExecutionService loguje mint jen).
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var repo = scope.ServiceProvider.GetService<ITokenProfileRepository>();
            if (repo == null) return "";
            var profile = await repo.GetByMintAsync(mint, ct);
            return profile?.Symbol ?? "";
        }
        catch
        {
            return "";
        }
    }

    private bool ShouldRefreshCache() =>
        (DateTime.UtcNow - _smartWalletsLoadedAtUtc).TotalSeconds >= _options.SmartWalletRefreshSeconds;

    private async Task RefreshSmartWalletsAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<IWalletPerformanceRepository>();
            var top = await repo.GetTopByScoreAsync(_options.MaxSmartWalletsCached, ct);
            var fresh = new HashSet<string>(StringComparer.Ordinal);
            foreach (var w in top)
            {
                if (w.PerformanceScore >= _options.MinPerformanceScore && !string.IsNullOrEmpty(w.Address))
                {
                    fresh.Add(w.Address);
                }
            }

            _smartWallets = fresh;
            _smartWalletsLoadedAtUtc = DateTime.UtcNow;
            _logger.LogInformation("SmartMoneyFollow cache refreshed: {Count} wallets (PerfScore ≥ {Min})",
                fresh.Count, _options.MinPerformanceScore);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "SmartMoneyFollow cache refresh failed (keeping previous {Count} wallets)",
                _smartWallets.Count);
        }
    }

    private static string Truncate(string addr) =>
        addr.Length <= 8 ? addr : $"{addr[..4]}…{addr[^4..]}";
}
