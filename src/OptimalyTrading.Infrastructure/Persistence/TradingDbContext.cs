using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class TradingDbContext : DbContext
{
    public DbSet<PumpPortalCreateEventEntity> PumpPortalCreateEvents => Set<PumpPortalCreateEventEntity>();
    public DbSet<V1SecurityCheckEntity> V1SecurityChecks => Set<V1SecurityCheckEntity>();
    public DbSet<V2DevWalletCheckEntity> V2DevWalletChecks => Set<V2DevWalletCheckEntity>();
    public DbSet<V3HoldersCheckEntity> V3HoldersChecks => Set<V3HoldersCheckEntity>();
    public DbSet<TokenTradeEntity> TokenTrades => Set<TokenTradeEntity>();
    public DbSet<V4VelocityCheckEntity> V4VelocityChecks => Set<V4VelocityCheckEntity>();
    public DbSet<SmartWalletEntity> SmartWallets => Set<SmartWalletEntity>();
    public DbSet<V5SmartMoneyCheckEntity> V5SmartMoneyChecks => Set<V5SmartMoneyCheckEntity>();
    public DbSet<TokenHolderSnapshotEntity> TokenHolderSnapshots => Set<TokenHolderSnapshotEntity>();
    public DbSet<WalletPerformanceEntity> WalletPerformances => Set<WalletPerformanceEntity>();
    public DbSet<WalletCoBuyerEdgeEntity> WalletCoBuyerEdges => Set<WalletCoBuyerEdgeEntity>();
    public DbSet<TokenSimilarityEdgeEntity> TokenSimilarityEdges => Set<TokenSimilarityEdgeEntity>();
    public DbSet<TokenProfileEntity> TokenProfiles => Set<TokenProfileEntity>();
    public DbSet<WalletFunderEdgeEntity> WalletFunderEdges => Set<WalletFunderEdgeEntity>();
    public DbSet<V6SocialCheckEntity> V6SocialChecks => Set<V6SocialCheckEntity>();
    public DbSet<NarrativeStateEntity> NarrativeStates => Set<NarrativeStateEntity>();
    public DbSet<DecisionLogEntity> DecisionLogs => Set<DecisionLogEntity>();
    public DbSet<PositionEntity> Positions => Set<PositionEntity>();
    public DbSet<MarketRegimeSnapshotEntity> MarketRegimeSnapshots => Set<MarketRegimeSnapshotEntity>();
    public DbSet<AdaptiveSettingEntity> AdaptiveSettings => Set<AdaptiveSettingEntity>();
    public DbSet<AdaptiveSettingHistoryEntity> AdaptiveSettingHistory => Set<AdaptiveSettingHistoryEntity>();
    public DbSet<HeliusApiUsageEntity> HeliusApiUsage => Set<HeliusApiUsageEntity>();

    public TradingDbContext(DbContextOptions<TradingDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigurePumpPortalEvents(modelBuilder);
        ConfigureV1SecurityChecks(modelBuilder);
        ConfigureV2DevWalletChecks(modelBuilder);
        ConfigureV3HoldersChecks(modelBuilder);
        ConfigureTokenTrades(modelBuilder);
        ConfigureV4VelocityChecks(modelBuilder);
        ConfigureSmartWallets(modelBuilder);
        ConfigureV5SmartMoneyChecks(modelBuilder);
        ConfigureTokenHolderSnapshots(modelBuilder);
        ConfigureWalletPerformances(modelBuilder);
        ConfigureWalletCoBuyerEdges(modelBuilder);
        ConfigureTokenSimilarityEdges(modelBuilder);
        ConfigureTokenProfiles(modelBuilder);
        ConfigureWalletFunderEdges(modelBuilder);
        ConfigureV6SocialChecks(modelBuilder);
        ConfigureNarrativeStates(modelBuilder);
        ConfigureDecisionLogs(modelBuilder);
        ConfigurePositions(modelBuilder);
        ConfigureMarketRegimeSnapshots(modelBuilder);
        ConfigureAdaptiveSettings(modelBuilder);
        ConfigureHeliusApiUsage(modelBuilder);
        base.OnModelCreating(modelBuilder);
    }

    private static void ConfigureHeliusApiUsage(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<HeliusApiUsageEntity>(b =>
        {
            b.ToTable("helius_api_usage");
            b.HasKey(x => x.Id);
            b.Property(x => x.BucketAtUtc).IsRequired();
            b.Property(x => x.Source).HasMaxLength(40).IsRequired();
            b.HasIndex(x => new { x.BucketAtUtc, x.Source }).IsUnique();
        });
    }

    private static void ConfigureAdaptiveSettings(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AdaptiveSettingEntity>(b =>
        {
            b.ToTable("adaptive_settings");
            b.HasKey(x => x.Key);
            b.Property(x => x.Key).HasMaxLength(100);
            b.Property(x => x.Value).HasPrecision(18, 6);
            b.Property(x => x.Source).HasMaxLength(20).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(500);
        });
        modelBuilder.Entity<AdaptiveSettingHistoryEntity>(b =>
        {
            b.ToTable("adaptive_setting_history");
            b.HasKey(x => x.Id);
            b.Property(x => x.Key).HasMaxLength(100).IsRequired();
            b.Property(x => x.OldValue).HasPrecision(18, 6);
            b.Property(x => x.NewValue).HasPrecision(18, 6);
            b.Property(x => x.Source).HasMaxLength(20).IsRequired();
            b.Property(x => x.Rationale).HasMaxLength(500);
            b.HasIndex(x => new { x.Key, x.ChangedAtUtc });
        });
    }

    private static void ConfigureMarketRegimeSnapshots(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MarketRegimeSnapshotEntity>(b =>
        {
            b.ToTable("market_regime_snapshots");
            b.HasKey(x => x.Id);
            b.Property(x => x.SnapshotAtUtc).IsRequired();
            b.Property(x => x.WindowHours).IsRequired();
            b.Property(x => x.PeakMultiP50).HasPrecision(18, 4);
            b.Property(x => x.PeakMultiP75).HasPrecision(18, 4);
            b.Property(x => x.PeakMultiP90).HasPrecision(18, 4);
            b.Property(x => x.PeakMultiMax).HasPrecision(18, 4);
            b.Property(x => x.PumpRatePct).HasPrecision(8, 2);
            b.Property(x => x.DeadDumpRatePct).HasPrecision(8, 2);
            b.Property(x => x.PositionWinRatePct).HasPrecision(8, 2);
            b.Property(x => x.RealizedPnLUsd).HasPrecision(18, 4);
            b.Property(x => x.RawJson).HasColumnType("jsonb");
            // Index pro chronologické queries (UI per-window timeline).
            b.HasIndex(x => new { x.WindowHours, x.SnapshotAtUtc });
        });
    }

    private static void ConfigurePositions(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PositionEntity>(b =>
        {
            b.ToTable("positions");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.Mint).HasMaxLength(64).IsRequired();
            b.Property(x => x.Symbol).HasMaxLength(64).IsRequired();
            b.Property(x => x.DecisionLogId);
            b.Property(x => x.EntryAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.EntryMarketCapSol).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.InvestedSol).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.InvestedUsd).HasColumnType("numeric(38,2)").IsRequired();
            b.Property(x => x.CurrentMarketCapSol).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.PeakMarketCapSol).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.TakeProfit1Hit).IsRequired();
            b.Property(x => x.TakeProfit2Hit).IsRequired();
            b.Property(x => x.TakeProfit3Hit).IsRequired();
            b.Property(x => x.StopLossHit).IsRequired();
            b.Property(x => x.RealizedPnLSol).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.RealizedPnLUsd).HasColumnType("numeric(38,2)").IsRequired();
            b.Property(x => x.ClosedAtUtc).HasColumnType("timestamptz");
            b.Property(x => x.ExecutionMode).IsRequired();
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(512);

            // Phase 8.1: latency timestamps + strategy attribution.
            b.Property(x => x.StrategyName).HasMaxLength(32).IsRequired().HasDefaultValue("score");
            b.Property(x => x.DetectedAtUtc).HasColumnType("timestamptz");
            b.Property(x => x.DecisionAtUtc).HasColumnType("timestamptz");
            b.Property(x => x.BuyExecutedAtUtc).HasColumnType("timestamptz");

            b.HasIndex(x => x.Mint).IsUnique();
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.EntryAtUtc);
            b.HasIndex(x => x.ClosedAtUtc);
            b.HasIndex(x => x.StrategyName);
        });
    }

    private static void ConfigureDecisionLogs(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DecisionLogEntity>(b =>
        {
            b.ToTable("decision_logs");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.Mint).HasMaxLength(64).IsRequired();
            b.Property(x => x.Symbol).HasMaxLength(64).IsRequired();
            b.Property(x => x.Name).HasMaxLength(256).IsRequired();
            b.Property(x => x.DevWallet).HasMaxLength(64).IsRequired();
            b.Property(x => x.DecidedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.DetectedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.Action).IsRequired();
            b.Property(x => x.V2Score).IsRequired();
            b.Property(x => x.V3Score).IsRequired();
            b.Property(x => x.V4Score).IsRequired();
            b.Property(x => x.V5Score).IsRequired();
            b.Property(x => x.V6Score).IsRequired();
            b.Property(x => x.Narrative).IsRequired();
            b.Property(x => x.NarrativeMultiplier).HasColumnType("numeric(4,2)").IsRequired();
            b.Property(x => x.Subtotal).IsRequired();
            b.Property(x => x.FinalScore).IsRequired();
            b.Property(x => x.MarketCapSolAtDecision).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.PeakMultiplier1h).HasColumnType("numeric(10,4)");
            b.Property(x => x.PeakMultiplier4h).HasColumnType("numeric(10,4)");
            b.Property(x => x.PeakMultiplier24h).HasColumnType("numeric(10,4)");
            b.Property(x => x.RatedAtUtc).HasColumnType("timestamptz");
            b.Property(x => x.Rating).IsRequired();

            // Idempotence: 1 decision per mint.
            b.HasIndex(x => x.Mint).IsUnique();
            b.HasIndex(x => x.DecidedAtUtc);
            b.HasIndex(x => x.FinalScore);
            b.HasIndex(x => new { x.Rating, x.DecidedAtUtc });
        });
    }

    private static void ConfigureNarrativeStates(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<NarrativeStateEntity>(b =>
        {
            b.ToTable("narrative_states");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.ComputedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.Category).IsRequired();
            b.Property(x => x.Volume24hSol).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.VolumePrev24hSol).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.TrendPct).HasColumnType("numeric(10,4)").IsRequired();
            b.Property(x => x.TokenCount24h).IsRequired();
            b.Property(x => x.PumpOutcomeCount24h).IsRequired();
            b.Property(x => x.Lifecycle).IsRequired();
            b.Property(x => x.IsDominant).IsRequired();
            b.Property(x => x.Multiplier).HasColumnType("numeric(4,2)").IsRequired();

            b.HasIndex(x => x.ComputedAtUtc);
            b.HasIndex(x => new { x.Category, x.ComputedAtUtc });
        });
    }

    private static void ConfigureV6SocialChecks(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<V6SocialCheckEntity>(b =>
        {
            b.ToTable("v6_social_checks");
            b.HasKey(x => new { x.Id, x.CheckedAtUtc });
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.CheckedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.Mint).HasMaxLength(64).IsRequired();
            b.Property(x => x.TwitterUrl).HasMaxLength(256);
            b.Property(x => x.TelegramUrl).HasMaxLength(256);
            b.Property(x => x.WebsiteUrl).HasMaxLength(256);
            b.Property(x => x.Labels).HasMaxLength(256);
            b.Property(x => x.HasDexScreenerPair).IsRequired();
            b.Property(x => x.Volume24hUsd).HasColumnType("numeric(38,2)");
            b.Property(x => x.Score).IsRequired();
            b.Property(x => x.Signal).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(512);
            b.Property(x => x.DurationMs).IsRequired();

            b.HasIndex(x => x.Mint);
            b.HasIndex(x => x.Score);
            b.HasIndex(x => new { x.Mint, x.CheckedAtUtc });
        });
    }

    private static void ConfigureWalletFunderEdges(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WalletFunderEdgeEntity>(b =>
        {
            b.ToTable("wallet_funder_edges");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.FundedWallet).HasMaxLength(64).IsRequired();
            b.Property(x => x.FunderWallet).HasMaxLength(64).IsRequired();
            b.Property(x => x.AmountSol).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.FundedAtSlot);
            b.Property(x => x.FundedAtUtc).HasColumnType("timestamptz");
            b.Property(x => x.DiscoveredAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.Error).HasMaxLength(256);

            b.HasIndex(x => x.FundedWallet).IsUnique();
            b.HasIndex(x => x.FunderWallet);
        });
    }

    private static void ConfigurePumpPortalEvents(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PumpPortalCreateEventEntity>(b =>
        {
            b.ToTable("pump_portal_create_events");
            // Composite PK: TimescaleDB hypertable vyžaduje partition column v PK + všech unique constraintech.
            b.HasKey(x => new { x.Id, x.ReceivedAtUtc });
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.ReceivedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.Signature).HasMaxLength(120).IsRequired();
            b.Property(x => x.Mint).HasMaxLength(64).IsRequired();
            b.Property(x => x.TraderPublicKey).HasMaxLength(64).IsRequired();
            b.Property(x => x.TxType).HasMaxLength(32).IsRequired();
            b.Property(x => x.BondingCurveKey).HasMaxLength(64).IsRequired();
            b.Property(x => x.Name).HasMaxLength(256).IsRequired();
            b.Property(x => x.Symbol).HasMaxLength(64).IsRequired();
            b.Property(x => x.Uri).HasMaxLength(512).IsRequired();
            b.Property(x => x.Pool).HasMaxLength(32).IsRequired();
            b.Property(x => x.RawJson).HasColumnType("jsonb").IsRequired();

            b.Property(x => x.InitialBuy).HasColumnType("numeric(38,9)");
            b.Property(x => x.SolAmount).HasColumnType("numeric(38,9)");
            b.Property(x => x.VTokensInBondingCurve).HasColumnType("numeric(38,9)");
            b.Property(x => x.VSolInBondingCurve).HasColumnType("numeric(38,9)");
            b.Property(x => x.MarketCapSol).HasColumnType("numeric(38,9)");
            b.Property(x => x.SchemaVersion).IsRequired();

            b.HasIndex(x => x.ReceivedAtUtc);
            b.HasIndex(x => x.Mint);
            b.HasIndex(x => x.TraderPublicKey);
            // Composite pro V2 burst query: WHERE TraderPublicKey = X AND ReceivedAtUtc >= Y.
            // Zrychluje CountByDevWalletSinceAsync z full scan na index seek.
            b.HasIndex(x => new { x.TraderPublicKey, x.ReceivedAtUtc });
            // Composite unique kvůli hypertable — Signature je v praxi unique, partition column je formalita.
            b.HasIndex(x => new { x.Signature, x.ReceivedAtUtc }).IsUnique();
        });
    }

    private static void ConfigureV1SecurityChecks(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<V1SecurityCheckEntity>(b =>
        {
            b.ToTable("v1_security_checks");
            // Composite PK rovnou (připraveno na hypertable v Phase 4).
            b.HasKey(x => new { x.Id, x.CheckedAtUtc });
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.CheckedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.Mint).HasMaxLength(64).IsRequired();
            b.Property(x => x.BondingCurveKey).HasMaxLength(64).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(512);
            b.Property(x => x.FailReasons).IsRequired();
            b.Property(x => x.IsToken2022).IsRequired();

            b.HasIndex(x => x.CheckedAtUtc);
            b.HasIndex(x => x.Mint);
            b.HasIndex(x => new { x.PassedV1, x.CheckedAtUtc });
            b.HasIndex(x => new { x.FailReasons, x.CheckedAtUtc });
        });
    }

    private static void ConfigureV2DevWalletChecks(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<V2DevWalletCheckEntity>(b =>
        {
            b.ToTable("v2_dev_wallet_checks");
            // Composite PK pripraveny na hypertable.
            b.HasKey(x => new { x.Id, x.CheckedAtUtc });
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.CheckedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.Mint).HasMaxLength(64).IsRequired();
            b.Property(x => x.DevWallet).HasMaxLength(64).IsRequired();
            b.Property(x => x.SolBalance).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.Notes).HasMaxLength(512);
            b.Property(x => x.Score).IsRequired();
            b.Property(x => x.FailReasons).IsRequired();
            // Phase D: dev reputation history
            b.Property(x => x.DevAvgPeakMultiplier).HasColumnType("numeric(10,4)").IsRequired();
            b.Property(x => x.DevPastPumpCount).IsRequired();
            b.Property(x => x.DevPastTokensCount).IsRequired();

            b.HasIndex(x => x.CheckedAtUtc);
            b.HasIndex(x => x.Mint);
            b.HasIndex(x => x.DevWallet);
            b.HasIndex(x => new { x.Score, x.CheckedAtUtc });
            b.HasIndex(x => new { x.FailReasons, x.CheckedAtUtc });
        });
    }

    private static void ConfigureV3HoldersChecks(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<V3HoldersCheckEntity>(b =>
        {
            b.ToTable("v3_holders_checks");
            b.HasKey(x => new { x.Id, x.CheckedAtUtc });
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.CheckedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.Mint).HasMaxLength(64).IsRequired();
            b.Property(x => x.DevWallet).HasMaxLength(64).IsRequired();
            b.Property(x => x.Top10ConcentrationPct).HasColumnType("numeric(5,2)").IsRequired();
            b.Property(x => x.DevHoldingPct).HasColumnType("numeric(5,2)").IsRequired();
            b.Property(x => x.BondingCurvePct).HasColumnType("numeric(5,2)").IsRequired();
            b.Property(x => x.TopHolderPct).HasColumnType("numeric(5,2)").IsRequired();
            b.Property(x => x.Notes).HasMaxLength(512);
            b.Property(x => x.Score).IsRequired();
            b.Property(x => x.FailReasons).IsRequired();

            b.HasIndex(x => x.CheckedAtUtc);
            b.HasIndex(x => x.Mint);
            b.HasIndex(x => x.DevWallet);
            b.HasIndex(x => new { x.Score, x.CheckedAtUtc });
            b.HasIndex(x => new { x.FailReasons, x.CheckedAtUtc });
        });
    }

    private static void ConfigureTokenTrades(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TokenTradeEntity>(b =>
        {
            b.ToTable("token_trades");
            // Composite PK kvůli hypertable (ReceivedAtUtc partition column).
            b.HasKey(x => new { x.Id, x.ReceivedAtUtc });
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.ReceivedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.Mint).HasMaxLength(64).IsRequired();
            b.Property(x => x.Signature).HasMaxLength(120).IsRequired();
            b.Property(x => x.TraderPublicKey).HasMaxLength(64).IsRequired();
            b.Property(x => x.TxType).HasMaxLength(8).IsRequired();
            b.Property(x => x.SolAmount).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.TokenAmount).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.NewTokenBalance).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.VSolInBondingCurve).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.VTokensInBondingCurve).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.MarketCapSol).HasColumnType("numeric(38,9)").IsRequired();
            // Pool může mít delší jména (např. pumpfun-amm-v3, raydium-cpmm) — varchar(64).
            b.Property(x => x.Pool).HasMaxLength(64).IsRequired();
            b.Property(x => x.RawJson).HasColumnType("jsonb").IsRequired();
            b.Property(x => x.SchemaVersion).IsRequired();

            b.HasIndex(x => x.ReceivedAtUtc);
            // Composite pro V4 window queries: WHERE Mint = X AND ReceivedAtUtc >= Y.
            b.HasIndex(x => new { x.Mint, x.ReceivedAtUtc });
            b.HasIndex(x => x.TraderPublicKey);
            // Idempotence — INSERT ON CONFLICT (Signature, ReceivedAtUtc) DO NOTHING.
            b.HasIndex(x => new { x.Signature, x.ReceivedAtUtc }).IsUnique();
        });
    }

    private static void ConfigureV4VelocityChecks(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<V4VelocityCheckEntity>(b =>
        {
            b.ToTable("v4_velocity_checks");
            b.HasKey(x => new { x.Id, x.CheckedAtUtc });
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.CheckedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.Mint).HasMaxLength(64).IsRequired();
            b.Property(x => x.TradeCount5m).IsRequired();
            b.Property(x => x.BuySol5m).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.SellSol5m).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.BuySellRatio5m).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.UniqueBuyers5m).IsRequired();
            b.Property(x => x.UniqueSellers5m).IsRequired();
            b.Property(x => x.TradesPerMinute5m).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.BuyerAcceleration).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.SolInflowTrend).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.Score).IsRequired();
            b.Property(x => x.Signal).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(512);
            b.Property(x => x.DurationMs).IsRequired();
            // Vlna 3 backtest fields
            b.Property(x => x.MarketCapSolAtCheck).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.OutcomeMcDeltaPct1h).HasColumnType("numeric(10,2)");
            b.Property(x => x.OutcomeStatus1h).IsRequired();
            // Phase C: Buyer identity counts
            b.Property(x => x.SmartBuyersCount5m).IsRequired();
            b.Property(x => x.WhaleBuyersCount5m).IsRequired();
            b.Property(x => x.SniperBuyersCount5m).IsRequired();
            b.Property(x => x.DeveloperBuyersCount5m).IsRequired();
            // Phase 4 doc-compliant: Liquidity Velocity additional metrics
            b.Property(x => x.AvgBuyTradeSizeSol).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.BigTradesCount5m).IsRequired();
            b.Property(x => x.WashTradingDetected).IsRequired();

            b.HasIndex(x => x.CheckedAtUtc);
            b.HasIndex(x => x.Mint);
            b.HasIndex(x => new { x.Score, x.CheckedAtUtc });
            b.HasIndex(x => new { x.Mint, x.CheckedAtUtc });
            // Pro V4BacktestWorker: najít nevalidované checks 60+ min staré.
            b.HasIndex(x => new { x.OutcomeStatus1h, x.CheckedAtUtc });
        });
    }

    private static void ConfigureSmartWallets(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SmartWalletEntity>(b =>
        {
            b.ToTable("smart_wallets");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.Address).HasMaxLength(64).IsRequired();
            b.Property(x => x.Label).HasMaxLength(128).IsRequired();
            b.Property(x => x.Category).IsRequired();
            b.Property(x => x.Source).HasMaxLength(128);
            b.Property(x => x.Notes).HasMaxLength(512);
            b.Property(x => x.IsActive).IsRequired();
            b.Property(x => x.AddedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.LastSeenAtUtc).HasColumnType("timestamptz");
            b.Property(x => x.BuyCount).IsRequired();
            b.Property(x => x.WinCount).IsRequired();
            b.Property(x => x.TokensCreatedCount).IsRequired();
            b.Property(x => x.TotalBuySolVolume).HasColumnType("numeric(38,9)").IsRequired();
            // Reputation — auto-derived by WalletReputationScorer
            b.Property(x => x.Reputation).IsRequired();
            b.Property(x => x.ReputationReason).HasMaxLength(256);
            b.Property(x => x.ReputationUpdatedAtUtc).HasColumnType("timestamptz");

            b.HasIndex(x => x.Address).IsUnique();
            b.HasIndex(x => new { x.IsActive, x.Category });
            b.HasIndex(x => new { x.Reputation, x.IsActive });
        });
    }

    private static void ConfigureTokenHolderSnapshots(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TokenHolderSnapshotEntity>(b =>
        {
            b.ToTable("token_holder_snapshots");
            b.HasKey(x => new { x.Id, x.SnapshotAtUtc });
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.SnapshotAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.Mint).HasMaxLength(64).IsRequired();
            b.Property(x => x.Rank).IsRequired();
            b.Property(x => x.TokenAccountAddress).HasMaxLength(64).IsRequired();
            b.Property(x => x.OwnerAddress).HasMaxLength(64).IsRequired();
            b.Property(x => x.UiAmount).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.PercentOfSupply).HasColumnType("numeric(5,2)").IsRequired();
            b.Property(x => x.HolderCategory).IsRequired();
            b.Property(x => x.IsDeveloperWallet).IsRequired();
            b.Property(x => x.IsBondingCurve).IsRequired();

            b.HasIndex(x => x.SnapshotAtUtc);
            b.HasIndex(x => new { x.Mint, x.SnapshotAtUtc });
            b.HasIndex(x => new { x.OwnerAddress, x.SnapshotAtUtc });
            b.HasIndex(x => new { x.HolderCategory, x.SnapshotAtUtc });
        });
    }

    private static void ConfigureWalletPerformances(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WalletPerformanceEntity>(b =>
        {
            b.ToTable("wallet_performances");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.Address).HasMaxLength(64).IsRequired();
            b.Property(x => x.LastComputedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.BuyTxCount).IsRequired();
            b.Property(x => x.SellTxCount).IsRequired();
            b.Property(x => x.DistinctTokensBought).IsRequired();
            b.Property(x => x.TotalBuySolVolume).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.TotalSellSolVolume).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.EstimatedRealizedPnLSol).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.WinningBuysCount).IsRequired();
            b.Property(x => x.LosingBuysCount).IsRequired();
            b.Property(x => x.NeutralBuysCount).IsRequired();
            b.Property(x => x.WinRate).HasColumnType("numeric(5,4)").IsRequired();
            b.Property(x => x.AvgHoldMinutes).HasColumnType("numeric(10,2)").IsRequired();
            b.Property(x => x.FreshBcBuyPct).HasColumnType("numeric(5,2)").IsRequired();
            b.Property(x => x.MatureBuyPct).HasColumnType("numeric(5,2)").IsRequired();
            b.Property(x => x.MedianUtcHour).IsRequired();
            b.Property(x => x.HourSpread).HasColumnType("numeric(5,2)").IsRequired();
            b.Property(x => x.BurstWindowsCount).IsRequired();
            b.Property(x => x.PerformanceScore).IsRequired();

            b.HasIndex(x => x.Address).IsUnique();
            b.HasIndex(x => x.PerformanceScore);
            b.HasIndex(x => x.WinRate);
        });
    }

    private static void ConfigureWalletCoBuyerEdges(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<WalletCoBuyerEdgeEntity>(b =>
        {
            b.ToTable("wallet_co_buyer_edges");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.WalletA).HasMaxLength(64).IsRequired();
            b.Property(x => x.WalletB).HasMaxLength(64).IsRequired();
            b.Property(x => x.SharedTokensCount).IsRequired();
            b.Property(x => x.SharedWinningTokensCount).IsRequired();
            b.Property(x => x.LastUpdatedAtUtc).HasColumnType("timestamptz").IsRequired();

            // Unique constraint na pair (A, B) — pair je sorted alphabetically.
            b.HasIndex(x => new { x.WalletA, x.WalletB }).IsUnique();
            b.HasIndex(x => x.WalletA);
            b.HasIndex(x => x.WalletB);
            b.HasIndex(x => x.SharedTokensCount);
            b.HasIndex(x => x.SharedWinningTokensCount);
        });
    }

    private static void ConfigureTokenSimilarityEdges(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TokenSimilarityEdgeEntity>(b =>
        {
            b.ToTable("token_similarity_edges");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.TokenA).HasMaxLength(64).IsRequired();
            b.Property(x => x.TokenB).HasMaxLength(64).IsRequired();
            b.Property(x => x.SharedBuyersCount).IsRequired();
            b.Property(x => x.UnionBuyersCount).IsRequired();
            b.Property(x => x.JaccardSimilarity).HasColumnType("numeric(5,4)").IsRequired();
            b.Property(x => x.TokenAOutcome).IsRequired();
            b.Property(x => x.TokenBOutcome).IsRequired();
            b.Property(x => x.LastUpdatedAtUtc).HasColumnType("timestamptz").IsRequired();

            b.HasIndex(x => new { x.TokenA, x.TokenB }).IsUnique();
            b.HasIndex(x => x.TokenA);
            b.HasIndex(x => x.TokenB);
            b.HasIndex(x => x.JaccardSimilarity);
            b.HasIndex(x => new { x.TokenAOutcome, x.TokenBOutcome });
        });
    }

    private static void ConfigureTokenProfiles(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TokenProfileEntity>(b =>
        {
            b.ToTable("token_profiles");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.Mint).HasMaxLength(64).IsRequired();
            b.Property(x => x.DevWallet).HasMaxLength(64).IsRequired();
            b.Property(x => x.Symbol).HasMaxLength(64).IsRequired();
            b.Property(x => x.Name).HasMaxLength(256).IsRequired();
            b.Property(x => x.FirstSeenAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.LastUpdatedAtUtc).HasColumnType("timestamptz").IsRequired();

            b.Property(x => x.PassedV1).IsRequired();
            b.Property(x => x.V1FailReasons).IsRequired();
            b.Property(x => x.IsToken2022).IsRequired();
            b.Property(x => x.V2Score).IsRequired();
            b.Property(x => x.V2FailReasons).IsRequired();
            b.Property(x => x.V3Score).IsRequired();
            b.Property(x => x.V3FailReasons).IsRequired();
            b.Property(x => x.Top10ConcentrationPct).HasColumnType("numeric(5,2)").IsRequired();
            b.Property(x => x.DevHoldingPct).HasColumnType("numeric(5,2)").IsRequired();
            b.Property(x => x.BondingCurvePct).HasColumnType("numeric(5,2)").IsRequired();
            b.Property(x => x.V3SmartHolders).IsRequired();
            b.Property(x => x.V3SniperHolders).IsRequired();
            b.Property(x => x.V3DeveloperSubWallets).IsRequired();
            b.Property(x => x.V4Score).IsRequired();
            b.Property(x => x.V4Signal).IsRequired();
            b.Property(x => x.V4TradeCount5m).IsRequired();
            b.Property(x => x.V4BuySellRatio).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.V4MarketCapSol).HasColumnType("numeric(38,9)").IsRequired();
            b.Property(x => x.V4SmartBuyers).IsRequired();
            b.Property(x => x.V4SniperBuyers).IsRequired();
            b.Property(x => x.V4DeveloperBuyers).IsRequired();
            b.Property(x => x.V4PumpOutcomes).IsRequired();
            b.Property(x => x.V4DumpOutcomes).IsRequired();
            b.Property(x => x.V5Score).IsRequired();
            b.Property(x => x.V5TotalSmartBuyers).IsRequired();
            // Phase 6 V6 Social
            b.Property(x => x.V6Score).IsRequired();
            b.Property(x => x.V6Signal).IsRequired();
            b.Property(x => x.V6HasTwitter).IsRequired();
            b.Property(x => x.V6HasTelegram).IsRequired();
            b.Property(x => x.V6HasWebsite).IsRequired();
            b.Property(x => x.V6Volume24hUsd).HasColumnType("numeric(38,2)");
            b.Property(x => x.ClusterMembersBought).IsRequired();
            b.Property(x => x.SimilarTokensCount).IsRequired();
            b.Property(x => x.SimilarPumpedTokensCount).IsRequired();
            b.Property(x => x.ClusterPumpHistoryScore).IsRequired();
            b.Property(x => x.TrustedBuyersCount).IsRequired();
            b.Property(x => x.BlacklistedBuyersCount).IsRequired();
            // V7 Narrative Rotace
            b.Property(x => x.NarrativeCategory).IsRequired();
            b.Property(x => x.NarrativeMultiplier).HasColumnType("numeric(4,2)").IsRequired();
            b.Property(x => x.Subtotal).IsRequired();
            b.Property(x => x.FinalScore).IsRequired();
            b.Property(x => x.PreviousFinalScore).IsRequired();
            b.Property(x => x.Status).IsRequired();
            b.Property(x => x.Summary).HasMaxLength(512);

            b.HasIndex(x => x.Mint).IsUnique();
            b.HasIndex(x => x.FinalScore);
            b.HasIndex(x => new { x.Status, x.LastUpdatedAtUtc });
            b.HasIndex(x => x.LastUpdatedAtUtc);
        });
    }

    private static void ConfigureV5SmartMoneyChecks(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<V5SmartMoneyCheckEntity>(b =>
        {
            b.ToTable("v5_smart_money_checks");
            b.HasKey(x => new { x.Id, x.CheckedAtUtc });
            b.Property(x => x.Id).UseIdentityAlwaysColumn();

            b.Property(x => x.CheckedAtUtc).HasColumnType("timestamptz").IsRequired();
            b.Property(x => x.Mint).HasMaxLength(64).IsRequired();
            b.Property(x => x.KolBuysCount).IsRequired();
            b.Property(x => x.WhaleBuysCount).IsRequired();
            b.Property(x => x.SmartMoneyBuysCount).IsRequired();
            b.Property(x => x.SniperBuysCount).IsRequired();
            b.Property(x => x.DeveloperFlagsCount).IsRequired();
            b.Property(x => x.TotalSmartBuyers).IsRequired();
            b.Property(x => x.Score).IsRequired();
            b.Property(x => x.Signal).IsRequired();
            b.Property(x => x.Notes).HasMaxLength(512);
            b.Property(x => x.DurationMs).IsRequired();
            // Phase A: weighted smart score (avg PerformanceScore napříč smart buyers).
            b.Property(x => x.WeightedSmartScore).IsRequired();

            b.HasIndex(x => x.CheckedAtUtc);
            b.HasIndex(x => x.Mint);
            b.HasIndex(x => new { x.Score, x.CheckedAtUtc });
        });
    }
}
