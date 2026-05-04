using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddV3HoldersChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "v3_holders_checks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    CheckedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    Mint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DevWallet = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Top10ConcentrationPct = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    DevHoldingPct = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    BondingCurvePct = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    TopHolderPct = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    HoldersTopN = table.Column<int>(type: "integer", nullable: false),
                    Score = table.Column<int>(type: "integer", nullable: false),
                    FailReasons = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    DurationMs = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_v3_holders_checks", x => new { x.Id, x.CheckedAtUtc });
                });

            migrationBuilder.CreateIndex(
                name: "IX_v3_holders_checks_DevWallet",
                table: "v3_holders_checks",
                column: "DevWallet");

            migrationBuilder.CreateIndex(
                name: "IX_v3_holders_checks_FailReasons_CheckedAtUtc",
                table: "v3_holders_checks",
                columns: new[] { "FailReasons", "CheckedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_v3_holders_checks_CheckedAtUtc",
                table: "v3_holders_checks",
                column: "CheckedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_v3_holders_checks_Mint",
                table: "v3_holders_checks",
                column: "Mint");

            migrationBuilder.CreateIndex(
                name: "IX_v3_holders_checks_Score_CheckedAtUtc",
                table: "v3_holders_checks",
                columns: new[] { "Score", "CheckedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "v3_holders_checks");
        }
    }
}
