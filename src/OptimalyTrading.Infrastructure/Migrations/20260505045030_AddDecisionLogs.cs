using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDecisionLogs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "decision_logs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    Mint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Symbol = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    DevWallet = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DecidedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    DetectedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    Action = table.Column<int>(type: "integer", nullable: false),
                    V2Score = table.Column<int>(type: "integer", nullable: false),
                    V3Score = table.Column<int>(type: "integer", nullable: false),
                    V4Score = table.Column<int>(type: "integer", nullable: false),
                    V5Score = table.Column<int>(type: "integer", nullable: false),
                    V6Score = table.Column<int>(type: "integer", nullable: false),
                    Narrative = table.Column<int>(type: "integer", nullable: false),
                    NarrativeMultiplier = table.Column<decimal>(type: "numeric(4,2)", nullable: false),
                    Subtotal = table.Column<int>(type: "integer", nullable: false),
                    FinalScore = table.Column<int>(type: "integer", nullable: false),
                    MarketCapSolAtDecision = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    PeakMultiplier1h = table.Column<decimal>(type: "numeric(10,4)", nullable: true),
                    PeakMultiplier4h = table.Column<decimal>(type: "numeric(10,4)", nullable: true),
                    PeakMultiplier24h = table.Column<decimal>(type: "numeric(10,4)", nullable: true),
                    RatedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: true),
                    Rating = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_decision_logs", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_decision_logs_DecidedAtUtc",
                table: "decision_logs",
                column: "DecidedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_decision_logs_FinalScore",
                table: "decision_logs",
                column: "FinalScore");

            migrationBuilder.CreateIndex(
                name: "IX_decision_logs_Mint",
                table: "decision_logs",
                column: "Mint",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_decision_logs_Rating_DecidedAtUtc",
                table: "decision_logs",
                columns: new[] { "Rating", "DecidedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "decision_logs");
        }
    }
}
