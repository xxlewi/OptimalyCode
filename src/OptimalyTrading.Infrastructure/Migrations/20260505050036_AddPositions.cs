using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPositions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "positions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    Mint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Symbol = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DecisionLogId = table.Column<long>(type: "bigint", nullable: true),
                    EntryAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    EntryMarketCapSol = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    InvestedSol = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    InvestedUsd = table.Column<decimal>(type: "numeric(38,2)", nullable: false),
                    CurrentMarketCapSol = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    PeakMarketCapSol = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    TakeProfit1Hit = table.Column<bool>(type: "boolean", nullable: false),
                    TakeProfit2Hit = table.Column<bool>(type: "boolean", nullable: false),
                    TakeProfit3Hit = table.Column<bool>(type: "boolean", nullable: false),
                    StopLossHit = table.Column<bool>(type: "boolean", nullable: false),
                    RealizedPnLSol = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    RealizedPnLUsd = table.Column<decimal>(type: "numeric(38,2)", nullable: false),
                    ClosedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: true),
                    ExecutionMode = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_positions", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_positions_ClosedAtUtc",
                table: "positions",
                column: "ClosedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_positions_EntryAtUtc",
                table: "positions",
                column: "EntryAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_positions_Mint",
                table: "positions",
                column: "Mint",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_positions_Status",
                table: "positions",
                column: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "positions");
        }
    }
}
