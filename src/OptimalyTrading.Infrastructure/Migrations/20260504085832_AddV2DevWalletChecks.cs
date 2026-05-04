using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddV2DevWalletChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "v2_dev_wallet_checks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    CheckedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    Mint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DevWallet = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TotalTokensCount = table.Column<int>(type: "integer", nullable: false),
                    RecentTokensCount = table.Column<int>(type: "integer", nullable: false),
                    WalletAgeDays = table.Column<int>(type: "integer", nullable: false),
                    SolBalance = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    Score = table.Column<int>(type: "integer", nullable: false),
                    FailReasons = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    DurationMs = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_v2_dev_wallet_checks", x => new { x.Id, x.CheckedAtUtc });
                });

            migrationBuilder.CreateIndex(
                name: "IX_v2_dev_wallet_checks_DevWallet",
                table: "v2_dev_wallet_checks",
                column: "DevWallet");

            migrationBuilder.CreateIndex(
                name: "IX_v2_dev_wallet_checks_FailReasons_CheckedAtUtc",
                table: "v2_dev_wallet_checks",
                columns: new[] { "FailReasons", "CheckedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_v2_dev_wallet_checks_CheckedAtUtc",
                table: "v2_dev_wallet_checks",
                column: "CheckedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_v2_dev_wallet_checks_Mint",
                table: "v2_dev_wallet_checks",
                column: "Mint");

            migrationBuilder.CreateIndex(
                name: "IX_v2_dev_wallet_checks_Score_CheckedAtUtc",
                table: "v2_dev_wallet_checks",
                columns: new[] { "Score", "CheckedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "v2_dev_wallet_checks");
        }
    }
}
