using Microsoft.EntityFrameworkCore;
using OptimalyTrading.Domain.Entities;

namespace OptimalyTrading.Infrastructure.Persistence;

public sealed class TradingDbContext : DbContext
{
    public DbSet<PumpPortalCreateEventEntity> PumpPortalCreateEvents => Set<PumpPortalCreateEventEntity>();

    public TradingDbContext(DbContextOptions<TradingDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PumpPortalCreateEventEntity>(b =>
        {
            b.ToTable("pump_portal_create_events");
            b.HasKey(x => x.Id);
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

            b.HasIndex(x => x.ReceivedAtUtc);
            b.HasIndex(x => x.Mint);
            b.HasIndex(x => x.TraderPublicKey);
            b.HasIndex(x => x.Signature).IsUnique();
        });

        base.OnModelCreating(modelBuilder);
    }
}
