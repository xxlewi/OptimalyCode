using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddV4BuyerIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DeveloperBuyersCount5m",
                table: "v4_velocity_checks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SmartBuyersCount5m",
                table: "v4_velocity_checks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SniperBuyersCount5m",
                table: "v4_velocity_checks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "WhaleBuyersCount5m",
                table: "v4_velocity_checks",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeveloperBuyersCount5m",
                table: "v4_velocity_checks");

            migrationBuilder.DropColumn(
                name: "SmartBuyersCount5m",
                table: "v4_velocity_checks");

            migrationBuilder.DropColumn(
                name: "SniperBuyersCount5m",
                table: "v4_velocity_checks");

            migrationBuilder.DropColumn(
                name: "WhaleBuyersCount5m",
                table: "v4_velocity_checks");
        }
    }
}
