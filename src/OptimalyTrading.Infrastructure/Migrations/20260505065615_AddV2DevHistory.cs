using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddV2DevHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "DevAvgPeakMultiplier",
                table: "v2_dev_wallet_checks",
                type: "numeric(10,4)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "DevPastPumpCount",
                table: "v2_dev_wallet_checks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "DevPastTokensCount",
                table: "v2_dev_wallet_checks",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DevAvgPeakMultiplier",
                table: "v2_dev_wallet_checks");

            migrationBuilder.DropColumn(
                name: "DevPastPumpCount",
                table: "v2_dev_wallet_checks");

            migrationBuilder.DropColumn(
                name: "DevPastTokensCount",
                table: "v2_dev_wallet_checks");
        }
    }
}
