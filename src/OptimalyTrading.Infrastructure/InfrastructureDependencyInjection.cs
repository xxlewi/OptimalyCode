using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OptimalyTrading.Application.Interfaces;
using OptimalyTrading.Infrastructure.Execution;
using OptimalyTrading.Infrastructure.Persistence;
using OptimalyTrading.Infrastructure.PumpPortal;
using OptimalyTrading.Infrastructure.Solana;
using OptimalyTrading.Infrastructure.Strategies;
using Solnet.Rpc;

namespace OptimalyTrading.Infrastructure;

public static class InfrastructureDependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Postgres")
            ?? throw new InvalidOperationException("ConnectionStrings:Postgres není nakonfigurovaný.");

        services.AddDbContext<TradingDbContext>(options =>
            options.UseNpgsql(connectionString, npgsql =>
            {
                npgsql.MigrationsHistoryTable("__ef_migrations_history");
            }));

        services.AddScoped<IPumpPortalEventRepository, PumpPortalEventRepository>();
        services.AddScoped<IV1SecurityCheckRepository, V1SecurityCheckRepository>();
        services.AddScoped<IV2DevWalletRepository, V2DevWalletRepository>();
        services.AddScoped<IV3HoldersRepository, V3HoldersRepository>();
        services.AddScoped<ITokenTradeRepository, TokenTradeRepository>();
        services.AddScoped<IV4VelocityRepository, V4VelocityRepository>();
        services.AddScoped<ISmartWalletRepository, SmartWalletRepository>();
        services.AddScoped<IV5SmartMoneyRepository, V5SmartMoneyRepository>();
        services.AddScoped<ITokenHolderSnapshotRepository, TokenHolderSnapshotRepository>();
        services.AddScoped<IWalletPerformanceRepository, WalletPerformanceRepository>();
        services.AddScoped<IWalletCoBuyerRepository, WalletCoBuyerRepository>();
        services.AddScoped<ITokenSimilarityRepository, TokenSimilarityRepository>();
        services.AddScoped<ITokenProfileRepository, TokenProfileRepository>();
        services.AddScoped<IWalletFunderRepository, WalletFunderRepository>();
        services.AddScoped<IV6SocialRepository, V6SocialRepository>();
        services.AddScoped<INarrativeRepository, NarrativeRepository>();
        services.AddScoped<IDecisionLogRepository, DecisionLogRepository>();
        services.AddScoped<IPositionRepository, PositionRepository>();
        services.AddScoped<IMarketRegimeRepository, MarketRegimeRepository>();
        // Adaptive settings = singleton in-memory cache + DB read-through (Phase 2).
        services.AddSingleton<IAdaptiveSettingsService, AdaptiveSettingsService>();
        // Helius API budget tracker — singleton counter, flushuje do DB každých 60s (Phase 8.0).
        services.AddSingleton<IHeliusUsageTracker, HeliusUsageTracker>();
        services.AddTransient<HeliusUsageHandler>();
        // Phase 8.7 DryRun guards (symmetric s Lightning) — MaxOpenPositions, MaxBuySolPerTrade.
        services.Configure<DryRunExecutionOptions>(configuration.GetSection(DryRunExecutionOptions.SectionName));

        // Phase 8.5 Lightning real executor — opt-in přes "Execution:Lightning:Enabled" + ApiKey.
        // Default DryRun (žádný real trade). Switching: pokud Enabled=true && ApiKey set → Lightning.
        services.Configure<LightningExecutionOptions>(configuration.GetSection(LightningExecutionOptions.SectionName));
        var lightningSection = configuration.GetSection(LightningExecutionOptions.SectionName);
        var lightningEnabled = lightningSection.GetValue<bool>("Enabled");
        var lightningApiKey = lightningSection.GetValue<string>("ApiKey");
        if (lightningEnabled && !string.IsNullOrEmpty(lightningApiKey))
        {
            services.AddHttpClient<LightningExecutionService>();
            services.AddScoped<IExecutionService>(sp => sp.GetRequiredService<LightningExecutionService>());
        }
        else
        {
            services.AddScoped<IExecutionService, DryRunExecutionService>();
        }

        // Phase 8.1 strategy foundation — singleton bus + registry + consumer worker.
        // Strategie samotné (smart-follow, reputation-gate, cluster) přibývají v Phase 8.2-8.4.
        services.AddSingleton<ITokenSignalBus, TokenSignalBus>();
        services.AddSingleton<IStrategyRegistry, StrategyRegistry>();
        services.AddHostedService<StrategySignalConsumerWorker>();

        // Phase 8.2 Smart Money Follow strategy — sleduje top performers v trade streamu.
        // Default Enabled=false — opt-in přes appsettings:Strategies:SmartMoneyFollow:Enabled.
        services.Configure<SmartMoneyFollowOptions>(configuration.GetSection(SmartMoneyFollowOptions.SectionName));
        services.AddSingleton<SmartMoneyFollowStrategy>();
        services.AddSingleton<IStrategy>(sp => sp.GetRequiredService<SmartMoneyFollowStrategy>());
        services.AddHostedService(sp => sp.GetRequiredService<SmartMoneyFollowStrategy>());

        // Phase 8.3 Reputation Gate strategy — trusted creator launchne nový mint → BUY.
        services.Configure<ReputationGateOptions>(configuration.GetSection(ReputationGateOptions.SectionName));
        services.AddSingleton<ReputationGateStrategy>();
        services.AddSingleton<IStrategy>(sp => sp.GetRequiredService<ReputationGateStrategy>());
        services.AddHostedService(sp => sp.GetRequiredService<ReputationGateStrategy>());

        // Phase 8.4 Cluster Sniper strategy — 3+ wallets ze známého clusteru kupí stejný mint <10s.
        services.Configure<ClusterSniperOptions>(configuration.GetSection(ClusterSniperOptions.SectionName));
        services.AddSingleton<ClusterSniperStrategy>();
        services.AddSingleton<IStrategy>(sp => sp.GetRequiredService<ClusterSniperStrategy>());
        services.AddHostedService(sp => sp.GetRequiredService<ClusterSniperStrategy>());

        // Phase 7 Alerts (Discord webhook + Telegram bot) — singleton HttpClient pro lehkou
        // POST koncovku, oba kanály opt-in přes appsettings (Alerts:Discord:Enabled, Alerts:Telegram:Enabled).
        services.Configure<AlertOptions>(configuration.GetSection(AlertOptions.SectionName));
        services.AddSingleton<IAlertNotifier>(sp =>
            new AlertNotifier(
                new HttpClient { Timeout = TimeSpan.FromSeconds(10) },
                sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AlertOptions>>(),
                sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<AlertNotifier>>()));
        // V7 Narrative — classifier (sync, no I/O) + service (cached state) + memory cache.
        services.AddMemoryCache();
        services.AddSingleton<INarrativeClassifier, NarrativeClassifier>();
        services.AddScoped<INarrativeService, NarrativeService>();
        // DexScreener client — singleton HttpClient (free tier, no auth, low concurrent load).
        services.AddSingleton<DexScreenerClient>(sp =>
            new DexScreenerClient(new HttpClient(), sp.GetRequiredService<Microsoft.Extensions.Logging.ILogger<DexScreenerClient>>()));
        services.AddScoped<ITokenScoreAggregator, TokenScoreAggregator>();

        // Solana RPC: konfigurovatelná URL přes appsettings.json (Solana:RpcUrl).
        services.Configure<SolanaOptions>(configuration.GetSection(SolanaOptions.SectionName));
        var solanaOpts = configuration.GetSection(SolanaOptions.SectionName).Get<SolanaOptions>() ?? new SolanaOptions();

        // Default IRpcClient (pro V1 ISolanaTokenQuery + V2 ISolanaWalletQuery).
        // Public mainnet tolerates getAccountInfo / getSignaturesForAddress / getBalance.
        services.AddSingleton<IRpcClient>(_ =>
            string.IsNullOrWhiteSpace(solanaOpts.RpcUrl)
                ? ClientFactory.GetClient(Cluster.MainNet)
                : ClientFactory.GetClient(solanaOpts.RpcUrl));

        services.AddSingleton<ISolanaTokenQuery, SolnetTokenQuery>();
        services.AddSingleton<ISolanaWalletQuery, SolnetWalletQuery>();

        // V3 holders má vlastní IRpcClient — typicky Helius (getTokenLargestAccounts blokované na public).
        // Pokud V3RpcUrl není nastaven, fallback na default RpcUrl (= public mainnet → V3 fail).
        services.AddSingleton<ISolanaHoldersQuery>(sp =>
        {
            var url = !string.IsNullOrWhiteSpace(solanaOpts.V3RpcUrl) ? solanaOpts.V3RpcUrl
                    : !string.IsNullOrWhiteSpace(solanaOpts.RpcUrl) ? solanaOpts.RpcUrl
                    : null;
            var rpc = string.IsNullOrWhiteSpace(url)
                ? ClientFactory.GetClient(Cluster.MainNet)
                : ClientFactory.GetClient(url);
            return new SolnetHoldersQuery(rpc, sp.GetRequiredService<Application.Interfaces.IHeliusUsageTracker>());
        });
        services.AddScoped<IV1SecurityCheckService, V1SecurityCheckService>();
        services.AddScoped<IV2DevWalletService, V2DevWalletService>();
        services.AddScoped<IV3HoldersService, V3HoldersService>();
        services.AddScoped<IV4VelocityService, V4VelocityService>();
        services.AddScoped<IV5SmartMoneyService, V5SmartMoneyService>();

        // V1 pipeline (feature flag).
        services.AddSingleton<V1SecurityCheckQueue>();
        services.AddSingleton<IV1SecurityCheckQueue>(sp => sp.GetRequiredService<V1SecurityCheckQueue>());
        if (solanaOpts.V1Enabled)
        {
            services.AddHostedService<V1SecurityCheckWorker>();
        }

        // Caches (V2 dev wallet + V3 holders) — in-memory nebo Redis dle config flag.
        if (solanaOpts.UseRedisCache)
        {
            var redisConn = solanaOpts.RedisConnectionString ?? "localhost:6380";
            services.AddSingleton<StackExchange.Redis.IConnectionMultiplexer>(_ =>
                StackExchange.Redis.ConnectionMultiplexer.Connect(redisConn));
            services.AddSingleton<IDevWalletCache, RedisDevWalletCache>();
            services.AddSingleton<IMintHoldersCache, RedisMintHoldersCache>();
        }
        else
        {
            services.AddSingleton<IDevWalletCache, DevWalletCache>();
            services.AddSingleton<IMintHoldersCache, MintHoldersCache>();
        }
        services.AddSingleton<V2DevWalletQueue>();
        services.AddSingleton<IV2DevWalletQueue>(sp => sp.GetRequiredService<V2DevWalletQueue>());
        if (solanaOpts.V2Enabled)
        {
            services.AddHostedService<V2DevWalletWorker>();
        }

        // V3 Holders pipeline (paralel s V2 — nezavisle factor).
        services.AddSingleton<V3HoldersQueue>();
        services.AddSingleton<IV3HoldersQueue>(sp => sp.GetRequiredService<V3HoldersQueue>());
        if (solanaOpts.V3Enabled)
        {
            services.AddHostedService<V3HoldersWorker>();
        }

        // V4 Velocity pipeline — kontinuální monitoring tracked mintů.
        // PumpPortalTradeStream = singleton WebSocket (subscribeTokenTrade).
        // V4SubscriptionManager = LRU pool 50 mintů.
        // V4VelocityWorker = periodic 30s loop (compute score + persist snapshot).
        services.AddSingleton<PumpPortalTradeStream>();
        services.AddSingleton<ITokenTradeStream>(sp => sp.GetRequiredService<PumpPortalTradeStream>());
        services.AddSingleton<IV4SubscriptionManager, V4SubscriptionManager>();
        if (solanaOpts.V4Enabled)
        {
            services.AddHostedService(sp => sp.GetRequiredService<PumpPortalTradeStream>());
            services.AddHostedService<V4VelocityWorker>();
            // V4 self-backtest — validuje predikce po 1h pro accuracy report.
            services.AddHostedService<V4BacktestWorker>();
        }

        // V5 Smart Money pipeline (paralel s V4 — nezávislý faktor).
        services.AddSingleton<V5SmartMoneyQueue>();
        services.AddSingleton<IV5SmartMoneyQueue>(sp => sp.GetRequiredService<V5SmartMoneyQueue>());
        if (solanaOpts.V5Enabled)
        {
            services.AddHostedService<V5SmartMoneyWorker>();
            // Network builder: self-derive 4 wallet categories z reálných on-chain dat.
            services.AddHostedService<WalletNetworkBuilder>();
            // Performance tracker: per-wallet PnL, win rate, hold duration, time patterns.
            services.AddHostedService<WalletPerformanceTracker>();
            // Cluster detector: graph edges (organized groups, smart clusters, rug rings).
            services.AddHostedService<WalletClusterDetector>();
            // Token similarity: follow-the-money detection (overlapping buyer communities).
            services.AddHostedService<TokenSimilarityDetector>();
            // V7 Narrative rotation detector — periodic 30 min computation per category.
            services.AddHostedService<NarrativeRotationDetector>();
            // Wallet reputation scorer — 15 min tick, classifies smart wallets do Trusted/Risky/Blacklisted.
            services.AddHostedService<WalletReputationScorer>();
            // Master aggregator: per-token profile combining V1-V6 + network signals + narrative multiplier.
            services.AddHostedService<TokenProfileAggregator>();
            // Decision outcome rater — periodicky (10 min) doplňuje peak multipliery + rating
            // pro decisions starší 1h (per docs/01-DETEKCE/99-scoring-algoritmus.md).
            services.AddHostedService<DecisionOutcomeRater>();
            // Funder tracker (Phase J): Solana RPC SOL transfers → rug ring proof.
            services.AddHostedService<WalletFunderTracker>();
            // V6 Social (Phase 6): DexScreener API social presence detection.
            services.AddHostedService<V6SocialWorker>();
        }

        // Execution worker (Phase 7) — DryRun simulation pozic, take-profit ladder.
        // Phase 8.8: ExecutionWorker = AutoBuy only. Update positions (TP/SL/trail) přesunuto do
        // PositionPriceMonitor (event-driven přes TradeStream broadcast, sub-second exits).
        if (solanaOpts.ExecutionEnabled)
        {
            services.AddHostedService<ExecutionWorker>();
            services.AddHostedService<PositionPriceMonitor>();
        }

        // Market regime aggregator (Phase 1.1): periodicky snapshotuje "stav trhu"
        // — peak distribution, pump rate, win rate — pro adaptivní kalibraci + UI dashboardy.
        services.AddHostedService<MarketRegimeAggregator>();

        // Cache warmer pro AdaptiveSettings (Phase 2 audit fix): pre-load při startu
        // + 60s refresh, aby workers nikdy nepoužívali default kvůli cache miss.
        services.AddHostedService<AdaptiveSettingsCacheWarmer>();

        // Helius usage flusher (Phase 8.0): in-memory tracker → DB každých 60s.
        services.AddHostedService<HeliusUsageFlusher>();

        // Adaptive calibrator (Phase 3): hodinová auto-kalibrace prahů z Market Regime
        // + Performance dat. Default: suggest-only mode (loguje doporučení, neaplikuje).
        services.AddHostedService<AdaptiveCalibrator>();

        // Real pipeline data service — čte z DB (PumpPortal, V1, TokenProfile, V4 sub mgr)
        // a poskytuje UI snapshot DTO. 5s tick refresh.
        services.AddSingleton<RealPipelineDataService>();
        services.AddSingleton<IPipelineDataService>(sp => sp.GetRequiredService<RealPipelineDataService>());
        services.AddHostedService(sp => sp.GetRequiredService<RealPipelineDataService>());

        // Bankroll = stub (no trading layer yet). UI Rozpocet.razor zobrazí prázdný stav.
        services.AddSingleton<IBankrollService, StubBankrollService>();

        services.AddSingleton<PumpPortalClient>();
        services.AddSingleton<IPumpPortalClient>(sp => sp.GetRequiredService<PumpPortalClient>());
        services.AddHostedService(sp => sp.GetRequiredService<PumpPortalClient>());

        return services;
    }
}
