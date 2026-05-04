using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class WalletNetworkMetrics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BuyCount",
                table: "smart_wallets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TokensCreatedCount",
                table: "smart_wallets",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "TotalBuySolVolume",
                table: "smart_wallets",
                type: "numeric(38,9)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "WinCount",
                table: "smart_wallets",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BuyCount",
                table: "smart_wallets");

            migrationBuilder.DropColumn(
                name: "TokensCreatedCount",
                table: "smart_wallets");

            migrationBuilder.DropColumn(
                name: "TotalBuySolVolume",
                table: "smart_wallets");

            migrationBuilder.DropColumn(
                name: "WinCount",
                table: "smart_wallets");
        }
    }
}
