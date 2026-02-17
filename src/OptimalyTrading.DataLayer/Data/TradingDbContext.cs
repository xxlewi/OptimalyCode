using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Domain.Models;

namespace OptimalyTrading.DataLayer.Data;

public class TradingDbContext : DbContext
{
    public TradingDbContext(DbContextOptions<TradingDbContext> options)
        : base(options)
    {
    }

    public DbSet<Instrument> Instruments => Set<Instrument>();
    public DbSet<Candle> Candles => Set<Candle>();
    public DbSet<TechnicalIndicators> TechnicalIndicators => Set<TechnicalIndicators>();
    public DbSet<Signal> Signals => Set<Signal>();
    public DbSet<ScreenConfig> ScreenConfigs => Set<ScreenConfig>();
    public DbSet<ScreenResult> ScreenResults => Set<ScreenResult>();
    public DbSet<Alert> Alerts => Set<Alert>();
    public DbSet<MarketRegime> MarketRegimes => Set<MarketRegime>();
    public DbSet<SectorPerformance> SectorPerformances => Set<SectorPerformance>();
    public DbSet<EconomicEvent> EconomicEvents => Set<EconomicEvent>();
    public DbSet<FundamentalData> FundamentalData => Set<FundamentalData>();
    public DbSet<SentimentScore> SentimentScores => Set<SentimentScore>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Instrument>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Ticker).IsRequired().HasMaxLength(20);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Exchange).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.Ticker).IsUnique();
            entity.HasIndex(e => e.MarketType);
        });

        modelBuilder.Entity<Candle>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Open).HasPrecision(18, 8);
            entity.Property(e => e.High).HasPrecision(18, 8);
            entity.Property(e => e.Low).HasPrecision(18, 8);
            entity.Property(e => e.Close).HasPrecision(18, 8);
            entity.HasIndex(e => new { e.InstrumentId, e.Timeframe, e.Timestamp }).IsUnique();
            entity.HasOne(e => e.Instrument)
                .WithMany()
                .HasForeignKey(e => e.InstrumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<TechnicalIndicators>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.RSI).HasPrecision(18, 4);
            entity.Property(e => e.MACD).HasPrecision(18, 8);
            entity.Property(e => e.MACDSignal).HasPrecision(18, 8);
            entity.Property(e => e.MACDHistogram).HasPrecision(18, 8);
            entity.Property(e => e.SMA20).HasPrecision(18, 8);
            entity.Property(e => e.SMA50).HasPrecision(18, 8);
            entity.Property(e => e.SMA200).HasPrecision(18, 8);
            entity.Property(e => e.EMA12).HasPrecision(18, 8);
            entity.Property(e => e.EMA26).HasPrecision(18, 8);
            entity.Property(e => e.BBUpper).HasPrecision(18, 8);
            entity.Property(e => e.BBMiddle).HasPrecision(18, 8);
            entity.Property(e => e.BBLower).HasPrecision(18, 8);
            entity.Property(e => e.ATR).HasPrecision(18, 8);
            entity.Property(e => e.ADX).HasPrecision(18, 4);
            entity.HasIndex(e => new { e.InstrumentId, e.Timeframe, e.Timestamp }).IsUnique();
            entity.HasOne(e => e.Instrument)
                .WithMany()
                .HasForeignKey(e => e.InstrumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Signal>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Confidence).HasPrecision(5, 2);
            entity.Property(e => e.StopLoss).HasPrecision(18, 8);
            entity.Property(e => e.TakeProfit).HasPrecision(18, 8);
            entity.Property(e => e.Modules).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.HasIndex(e => new { e.InstrumentId, e.GeneratedAt });
            entity.HasIndex(e => e.Direction);
            entity.HasOne(e => e.Instrument)
                .WithMany(i => i.Signals)
                .HasForeignKey(e => e.InstrumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<ScreenConfig>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Parameters).IsRequired();
            entity.HasIndex(e => e.ScreenType);
            entity.HasIndex(e => e.CreatedAt);
        });

        modelBuilder.Entity<ScreenResult>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Score).HasPrecision(5, 2);
            entity.Property(e => e.MetricsJson).IsRequired();
            entity.HasIndex(e => new { e.ScreenConfigId, e.ScreenedAt });
            entity.HasIndex(e => new { e.InstrumentId, e.ScreenedAt });
            entity.HasOne(e => e.ScreenConfig)
                .WithMany()
                .HasForeignKey(e => e.ScreenConfigId)
                .OnDelete(DeleteBehavior.Cascade);
            entity.HasOne(e => e.Instrument)
                .WithMany()
                .HasForeignKey(e => e.InstrumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Alert>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Message).IsRequired().HasMaxLength(1000);
            entity.Property(e => e.Status).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => new { e.Status, e.TriggeredAt });
            entity.HasIndex(e => e.InstrumentId);
            entity.HasOne(e => e.Instrument)
                .WithMany()
                .HasForeignKey(e => e.InstrumentId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<MarketRegime>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.VIX).HasPrecision(18, 4);
            entity.Property(e => e.SPYChange).HasPrecision(18, 4);
            entity.Property(e => e.DXYValue).HasPrecision(18, 4);
            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.HasIndex(e => e.Timestamp).IsUnique();
            entity.HasIndex(e => e.RegimeType);
        });

        modelBuilder.Entity<SectorPerformance>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SectorName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.ETFTicker).IsRequired().HasMaxLength(20);
            entity.Property(e => e.ChangePercent).HasPrecision(18, 4);
            entity.Property(e => e.Momentum).HasPrecision(18, 4);
            entity.HasIndex(e => new { e.SectorName, e.Timestamp });
            entity.HasIndex(e => e.ETFTicker);
        });

        modelBuilder.Entity<EconomicEvent>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Impact).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Currency).IsRequired().HasMaxLength(10);
            entity.Property(e => e.Actual).HasMaxLength(50);
            entity.Property(e => e.Forecast).HasMaxLength(50);
            entity.Property(e => e.Previous).HasMaxLength(50);
            entity.HasIndex(e => e.EventDateTime);
            entity.HasIndex(e => new { e.Currency, e.Impact });
        });

        modelBuilder.Entity<FundamentalData>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.PE).HasPrecision(18, 4);
            entity.Property(e => e.PEG).HasPrecision(18, 4);
            entity.Property(e => e.DebtToEquity).HasPrecision(18, 4);
            entity.Property(e => e.Revenue).HasPrecision(18, 2);
            entity.Property(e => e.FreeCashFlow).HasPrecision(18, 2);
            entity.Property(e => e.EPS).HasPrecision(18, 4);
            entity.HasIndex(e => new { e.InstrumentId, e.UpdatedAt });
            entity.HasOne(e => e.Instrument)
                .WithMany()
                .HasForeignKey(e => e.InstrumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SentimentScore>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Score).HasPrecision(18, 4);
            entity.Property(e => e.SourcesJson).IsRequired();
            entity.Property(e => e.Summary).HasMaxLength(2000);
            entity.HasIndex(e => new { e.InstrumentId, e.CalculatedAt });
            entity.HasOne(e => e.Instrument)
                .WithMany()
                .HasForeignKey(e => e.InstrumentId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
