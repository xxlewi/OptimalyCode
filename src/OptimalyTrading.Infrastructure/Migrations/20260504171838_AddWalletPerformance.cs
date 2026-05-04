using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWalletPerformance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "wallet_performances",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    Address = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    LastComputedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    BuyTxCount = table.Column<int>(type: "integer", nullable: false),
                    SellTxCount = table.Column<int>(type: "integer", nullable: false),
                    DistinctTokensBought = table.Column<int>(type: "integer", nullable: false),
                    TotalBuySolVolume = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    TotalSellSolVolume = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    EstimatedRealizedPnLSol = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    WinningBuysCount = table.Column<int>(type: "integer", nullable: false),
                    LosingBuysCount = table.Column<int>(type: "integer", nullable: false),
                    NeutralBuysCount = table.Column<int>(type: "integer", nullable: false),
                    WinRate = table.Column<decimal>(type: "numeric(5,4)", nullable: false),
                    AvgHoldMinutes = table.Column<decimal>(type: "numeric(10,2)", nullable: false),
                    FreshBcBuyPct = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    MatureBuyPct = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    MedianUtcHour = table.Column<int>(type: "integer", nullable: false),
                    HourSpread = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    BurstWindowsCount = table.Column<int>(type: "integer", nullable: false),
                    PerformanceScore = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wallet_performances", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_wallet_performances_Address",
                table: "wallet_performances",
                column: "Address",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wallet_performances_PerformanceScore",
                table: "wallet_performances",
                column: "PerformanceScore");

            migrationBuilder.CreateIndex(
                name: "IX_wallet_performances_WinRate",
                table: "wallet_performances",
                column: "WinRate");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wallet_performances");
        }
    }
}
