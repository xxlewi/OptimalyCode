using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTokenProfiles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "token_profiles",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    Mint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    DevWallet = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Symbol = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    FirstSeenAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    LastUpdatedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    PassedV1 = table.Column<bool>(type: "boolean", nullable: false),
                    V1FailReasons = table.Column<int>(type: "integer", nullable: false),
                    IsToken2022 = table.Column<bool>(type: "boolean", nullable: false),
                    V2Score = table.Column<int>(type: "integer", nullable: false),
                    V2FailReasons = table.Column<int>(type: "integer", nullable: false),
                    V3Score = table.Column<int>(type: "integer", nullable: false),
                    V3FailReasons = table.Column<int>(type: "integer", nullable: false),
                    Top10ConcentrationPct = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    DevHoldingPct = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    BondingCurvePct = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    V3SmartHolders = table.Column<int>(type: "integer", nullable: false),
                    V3SniperHolders = table.Column<int>(type: "integer", nullable: false),
                    V3DeveloperSubWallets = table.Column<int>(type: "integer", nullable: false),
                    V4Score = table.Column<int>(type: "integer", nullable: false),
                    V4Signal = table.Column<int>(type: "integer", nullable: false),
                    V4TradeCount5m = table.Column<int>(type: "integer", nullable: false),
                    V4BuySellRatio = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    V4MarketCapSol = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    V4SmartBuyers = table.Column<int>(type: "integer", nullable: false),
                    V4SniperBuyers = table.Column<int>(type: "integer", nullable: false),
                    V4DeveloperBuyers = table.Column<int>(type: "integer", nullable: false),
                    V4PumpOutcomes = table.Column<int>(type: "integer", nullable: false),
                    V4DumpOutcomes = table.Column<int>(type: "integer", nullable: false),
                    V5Score = table.Column<int>(type: "integer", nullable: false),
                    V5TotalSmartBuyers = table.Column<int>(type: "integer", nullable: false),
                    ClusterMembersBought = table.Column<int>(type: "integer", nullable: false),
                    SimilarTokensCount = table.Column<int>(type: "integer", nullable: false),
                    SimilarPumpedTokensCount = table.Column<int>(type: "integer", nullable: false),
                    FinalScore = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    Summary = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_token_profiles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_token_profiles_FinalScore",
                table: "token_profiles",
                column: "FinalScore");

            migrationBuilder.CreateIndex(
                name: "IX_token_profiles_LastUpdatedAtUtc",
                table: "token_profiles",
                column: "LastUpdatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_token_profiles_Mint",
                table: "token_profiles",
                column: "Mint",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_token_profiles_Status_LastUpdatedAtUtc",
                table: "token_profiles",
                columns: new[] { "Status", "LastUpdatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "token_profiles");
        }
    }
}
