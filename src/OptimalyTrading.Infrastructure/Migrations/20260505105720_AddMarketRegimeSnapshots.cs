using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMarketRegimeSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "market_regime_snapshots",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SnapshotAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    WindowHours = table.Column<int>(type: "integer", nullable: false),
                    TokensDetected = table.Column<int>(type: "integer", nullable: false),
                    V1Checked = table.Column<int>(type: "integer", nullable: false),
                    V1Passed = table.Column<int>(type: "integer", nullable: false),
                    V2Checked = table.Column<int>(type: "integer", nullable: false),
                    V3Checked = table.Column<int>(type: "integer", nullable: false),
                    V4Checked = table.Column<int>(type: "integer", nullable: false),
                    V4Validated = table.Column<int>(type: "integer", nullable: false),
                    V4PumpCount = table.Column<int>(type: "integer", nullable: false),
                    V4DumpCount = table.Column<int>(type: "integer", nullable: false),
                    V4NeutralCount = table.Column<int>(type: "integer", nullable: false),
                    V5Checked = table.Column<int>(type: "integer", nullable: false),
                    V6Checked = table.Column<int>(type: "integer", nullable: false),
                    DecisionsLogged = table.Column<int>(type: "integer", nullable: false),
                    DecisionsWatch = table.Column<int>(type: "integer", nullable: false),
                    DecisionsBuy = table.Column<int>(type: "integer", nullable: false),
                    DecisionsStrongBuy = table.Column<int>(type: "integer", nullable: false),
                    PeakMultiP50 = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PeakMultiP75 = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PeakMultiP90 = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PeakMultiMax = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PumpRatePct = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    DeadDumpRatePct = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    PositionsClosed = table.Column<int>(type: "integer", nullable: false),
                    PositionsWinners = table.Column<int>(type: "integer", nullable: false),
                    PositionWinRatePct = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: false),
                    RealizedPnLUsd = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    SampleSize = table.Column<int>(type: "integer", nullable: false),
                    RawJson = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_market_regime_snapshots", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_market_regime_snapshots_WindowHours_SnapshotAtUtc",
                table: "market_regime_snapshots",
                columns: new[] { "WindowHours", "SnapshotAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "market_regime_snapshots");
        }
    }
}
