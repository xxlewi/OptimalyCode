using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddV4LiquidityVelocity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "AvgBuyTradeSizeSol",
                table: "v4_velocity_checks",
                type: "numeric(38,9)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "BigTradesCount5m",
                table: "v4_velocity_checks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "WashTradingDetected",
                table: "v4_velocity_checks",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AvgBuyTradeSizeSol",
                table: "v4_velocity_checks");

            migrationBuilder.DropColumn(
                name: "BigTradesCount5m",
                table: "v4_velocity_checks");

            migrationBuilder.DropColumn(
                name: "WashTradingDetected",
                table: "v4_velocity_checks");
        }
    }
}
