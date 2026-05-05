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
/// Phase 8.4 Cluster Sniper. Když 3+ unique wallets ze známých clusterů (wallet_co_buyer_edges
/// SharedTokensCount ≥ 3) kupí stejný mint v 10s okně → emit <see cref="TokenSignal"/> confidence 78.
///
/// Confidence pod smart-follow (80) — cluster může být wash-trading ring. Sub-window 10s (vs 30s
/// u smart-follow) protože clustery jsou tightly coordinated, signál je pevný.
/// </summary>
public sealed class ClusterSniperStrategy : BackgroundService, IStrategy
{
    public string Name => "cluster";
    public string Description => "3+ wallets ze známého clusteru kupí stejný mint <10s → BUY.";
    public bool Enabled => _options.Enabled;

    private readonly ITokenTradeStream _stream;
    private readonly ITokenSignalBus _bus;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ClusterSniperOptions _options;
    private readonly ILogger<ClusterSniperStrategy> _logger;

    private volatile HashSet<string> _clusterWallets = new();
    private DateTime _clusterWalletsLoadedAtUtc = DateTime.MinValue;

    private readonly ConcurrentDictionary<string, MintBuyWindow> _windows = new();
    private readonly ConcurrentDictionary<string, DateTime> _publishedAtUtc = new();

    public ClusterSniperStrategy(
        ITokenTradeStream stream,
        ITokenSignalBus bus,
        IServiceScopeFactory scopeFactory,
        IOptions<ClusterSniperOptions> options,
        ILogger<ClusterSniperStrategy> logger)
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
        public readonly List<(string Wallet, DateTime At)> Buys = new();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("ClusterSniperStrategy disabled, skip");
            return;
        }

        _logger.LogInformation(
            "ClusterSniperStrategy starting — minShared={Shared}, minBuyers={Buyers}, window={Win}s, cooldown={Cd}s",
            _options.MinSharedTokens, _options.MinUniqueClusterBuyers, _options.WindowSeconds, _options.CooldownSeconds);

        await RefreshClusterWalletsAsync(stoppingToken);

        try
        {
            await foreach (var trade in _stream.SubscribeAsync(stoppingToken))
            {
                if (stoppingToken.IsCancellationRequested) break;

                if (ShouldRefreshCache())
                {
                    await RefreshClusterWalletsAsync(stoppingToken);
                }

                try
                {
                    await ProcessTradeAsync(trade, stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "ClusterSniper processing failed: mint={Mint} wallet={Wallet}",
                        trade.Mint, trade.TraderPublicKey);
                }
            }
        }
        catch (OperationCanceledException) { /* shutdown */ }

        _logger.LogInformation("ClusterSniperStrategy stopped");
    }

    private async Task ProcessTradeAsync(Domain.Entities.TokenTradeEntity trade, CancellationToken ct)
    {
        if (!string.Equals(trade.TxType, "buy", StringComparison.Ordinal)) return;
        if (string.IsNullOrEmpty(trade.TraderPublicKey)) return;
        if (!_clusterWallets.Contains(trade.TraderPublicKey)) return;

        if (_publishedAtUtc.TryGetValue(trade.Mint, out var lastPub))
        {
            if ((DateTime.UtcNow - lastPub).TotalSeconds < _options.CooldownSeconds) return;
        }

        var window = _windows.GetOrAdd(trade.Mint, _ => new MintBuyWindow());
        var threshold = TimeSpan.FromSeconds(_options.WindowSeconds);
        var cutoff = trade.ReceivedAtUtc - threshold;
        int uniqueBuyersInWindow;
        List<string> buyersList;

        lock (window.Sync)
        {
            window.Buys.RemoveAll(b => b.At < cutoff);
            if (!window.Buys.Any(b => b.Wallet == trade.TraderPublicKey))
            {
                window.Buys.Add((trade.TraderPublicKey, trade.ReceivedAtUtc));
            }
            uniqueBuyersInWindow = window.Buys.Count;
            buyersList = window.Buys.Select(b => b.Wallet).ToList();
        }

        if (uniqueBuyersInWindow < _options.MinUniqueClusterBuyers) return;

        // Phase 8.7: post-pump filter — refuse pokud token už pumpnul a klesá. Compound s peak-MC bug
        // by způsobil instant trail-exit. Lookback 5min, max 15% drawdown od recent peak.
        bool nearPeak;
        using (var scope = _scopeFactory.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TradingDbContext>();
            nearPeak = await PostPumpFilter.IsEntryNearRecentPeakAsync(db, trade.Mint, trade.MarketCapSol, ct);
        }
        if (!nearPeak)
        {
            _logger.LogInformation(
                "ClusterSniper signal REJECT post-pump — mint={Mint} entryMC={Mc} (>{Drop:P0} pod recent peak)",
                trade.Mint, trade.MarketCapSol, PostPumpFilter.MaxAllowedDrawdownFromPeak);
            return;
        }

        if (!_publishedAtUtc.TryAdd(trade.Mint, DateTime.UtcNow)) return; // double-emit guard

        var symbol = await ResolveSymbolAsync(trade.Mint, ct);
        var detectedAt = window.Buys.FirstOrDefault().At;
        if (detectedAt == default) detectedAt = trade.ReceivedAtUtc;

        var reason = $"cluster: {uniqueBuyersInWindow} cluster wallets " +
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
            "ClusterSniper signal — mint={Mint} buyers={Buyers} mc={Mc} conf={Conf}",
            trade.Mint, uniqueBuyersInWindow, trade.MarketCapSol, _options.Confidence);
    }

    private async Task<string> ResolveSymbolAsync(string mint, CancellationToken ct)
    {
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
        (DateTime.UtcNow - _clusterWalletsLoadedAtUtc).TotalSeconds >= _options.CacheRefreshSeconds;

    private async Task RefreshClusterWalletsAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var repo = scope.ServiceProvider.GetRequiredService<IWalletCoBuyerRepository>();
            var wallets = await repo.GetWalletsInClustersAsync(_options.MinSharedTokens, ct);
            var fresh = new HashSet<string>(wallets.Where(w => !string.IsNullOrEmpty(w)), StringComparer.Ordinal);

            _clusterWallets = fresh;
            _clusterWalletsLoadedAtUtc = DateTime.UtcNow;
            _logger.LogInformation(
                "ClusterSniper cache refreshed: {Count} cluster wallets (SharedTokens ≥ {Min})",
                fresh.Count, _options.MinSharedTokens);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "ClusterSniper cache refresh failed (keeping previous {Count})", _clusterWallets.Count);
        }
    }

    private static string Truncate(string addr) =>
        addr.Length <= 8 ? addr : $"{addr[..4]}…{addr[^4..]}";
}
