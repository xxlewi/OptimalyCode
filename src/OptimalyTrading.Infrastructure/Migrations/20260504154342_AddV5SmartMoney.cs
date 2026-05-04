using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddV5SmartMoney : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "smart_wallets",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    Address = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Label = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    Source = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    Notes = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AddedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    LastSeenAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: true),
                    WeightOverride = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_smart_wallets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "v5_smart_money_checks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    CheckedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    Mint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    KolBuysCount = table.Column<int>(type: "integer", nullable: false),
                    WhaleBuysCount = table.Column<int>(type: "integer", nullable: false),
                    SmartMoneyBuysCount = table.Column<int>(type: "integer", nullable: false),
                    SniperBuysCount = table.Column<int>(type: "integer", nullable: false),
                    DeveloperFlagsCount = table.Column<int>(type: "integer", nullable: false),
                    TotalSmartBuyers = table.Column<int>(type: "integer", nullable: false),
                    Score = table.Column<int>(type: "integer", nullable: false),
                    Signal = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    DurationMs = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_v5_smart_money_checks", x => new { x.Id, x.CheckedAtUtc });
                });

            migrationBuilder.CreateIndex(
                name: "IX_smart_wallets_Address",
                table: "smart_wallets",
                column: "Address",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_smart_wallets_IsActive_Category",
                table: "smart_wallets",
                columns: new[] { "IsActive", "Category" });

            migrationBuilder.CreateIndex(
                name: "IX_v5_smart_money_checks_CheckedAtUtc",
                table: "v5_smart_money_checks",
                column: "CheckedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_v5_smart_money_checks_Mint",
                table: "v5_smart_money_checks",
                column: "Mint");

            migrationBuilder.CreateIndex(
                name: "IX_v5_smart_money_checks_Score_CheckedAtUtc",
                table: "v5_smart_money_checks",
                columns: new[] { "Score", "CheckedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "smart_wallets");

            migrationBuilder.DropTable(
                name: "v5_smart_money_checks");
        }
    }
}
