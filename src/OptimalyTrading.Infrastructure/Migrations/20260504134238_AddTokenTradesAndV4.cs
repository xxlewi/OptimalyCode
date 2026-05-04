using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTokenTradesAndV4 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "token_trades",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    ReceivedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    Mint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Signature = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    TraderPublicKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TxType = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    SolAmount = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    TokenAmount = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    NewTokenBalance = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    VSolInBondingCurve = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    VTokensInBondingCurve = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    MarketCapSol = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    Pool = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    RawJson = table.Column<string>(type: "jsonb", nullable: false),
                    SchemaVersion = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_token_trades", x => new { x.Id, x.ReceivedAtUtc });
                });

            migrationBuilder.CreateTable(
                name: "v4_velocity_checks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    CheckedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    Mint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TradeCount5m = table.Column<int>(type: "integer", nullable: false),
                    BuySol5m = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    SellSol5m = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    BuySellRatio5m = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    UniqueBuyers5m = table.Column<int>(type: "integer", nullable: false),
                    UniqueSellers5m = table.Column<int>(type: "integer", nullable: false),
                    TradesPerMinute5m = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    BuyerAcceleration = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    SolInflowTrend = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    Score = table.Column<int>(type: "integer", nullable: false),
                    Signal = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    DurationMs = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_v4_velocity_checks", x => new { x.Id, x.CheckedAtUtc });
                });

            migrationBuilder.CreateIndex(
                name: "IX_token_trades_Mint_ReceivedAtUtc",
                table: "token_trades",
                columns: new[] { "Mint", "ReceivedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_token_trades_ReceivedAtUtc",
                table: "token_trades",
                column: "ReceivedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_token_trades_Signature_ReceivedAtUtc",
                table: "token_trades",
                columns: new[] { "Signature", "ReceivedAtUtc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_token_trades_TraderPublicKey",
                table: "token_trades",
                column: "TraderPublicKey");

            migrationBuilder.CreateIndex(
                name: "IX_v4_velocity_checks_CheckedAtUtc",
                table: "v4_velocity_checks",
                column: "CheckedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_v4_velocity_checks_Mint",
                table: "v4_velocity_checks",
                column: "Mint");

            migrationBuilder.CreateIndex(
                name: "IX_v4_velocity_checks_Mint_CheckedAtUtc",
                table: "v4_velocity_checks",
                columns: new[] { "Mint", "CheckedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_v4_velocity_checks_Score_CheckedAtUtc",
                table: "v4_velocity_checks",
                columns: new[] { "Score", "CheckedAtUtc" });

            // TimescaleDB hypertable conversion pro token_trades.
            // High volume time-series: 50 tracked mints × ~50 trades/min ≈ 2500/min = 3.6M/day.
            // Hypertable s 1-hour chunks pro rychle window queries (5m/1m).
            migrationBuilder.Sql(@"
                SELECT create_hypertable(
                    'token_trades',
                    'ReceivedAtUtc',
                    chunk_time_interval => INTERVAL '1 hour',
                    migrate_data => true,
                    if_not_exists => true
                );
            ");

            // Compression: starší než 24h → komprimovat (10-100× úspora).
            migrationBuilder.Sql(@"
                ALTER TABLE token_trades SET (
                    timescaledb.compress,
                    timescaledb.compress_segmentby = '""Mint""',
                    timescaledb.compress_orderby = '""ReceivedAtUtc"" DESC'
                );
            ");

            migrationBuilder.Sql(
                "SELECT add_compression_policy('token_trades', INTERVAL '24 hours', if_not_exists => true);");

            // Retention policy: starší než 30 dnů smazat (V4 score jen z recent windows, historie nepotřeba).
            migrationBuilder.Sql(
                "SELECT add_retention_policy('token_trades', INTERVAL '30 days', if_not_exists => true);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("SELECT remove_retention_policy('token_trades', if_exists => true);");
            migrationBuilder.Sql("SELECT remove_compression_policy('token_trades', if_exists => true);");

            migrationBuilder.DropTable(
                name: "token_trades");

            migrationBuilder.DropTable(
                name: "v4_velocity_checks");
        }
    }
}
