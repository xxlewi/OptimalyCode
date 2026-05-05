using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWalletReputation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Reputation",
                table: "smart_wallets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ReputationReason",
                table: "smart_wallets",
                type: "character varying(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReputationUpdatedAtUtc",
                table: "smart_wallets",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_smart_wallets_Reputation_IsActive",
                table: "smart_wallets",
                columns: new[] { "Reputation", "IsActive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_smart_wallets_Reputation_IsActive",
                table: "smart_wallets");

            migrationBuilder.DropColumn(
                name: "Reputation",
                table: "smart_wallets");

            migrationBuilder.DropColumn(
                name: "ReputationReason",
                table: "smart_wallets");

            migrationBuilder.DropColumn(
                name: "ReputationUpdatedAtUtc",
                table: "smart_wallets");
        }
    }
}
