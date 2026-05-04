using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class V4BacktestFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "MarketCapSolAtCheck",
                table: "v4_velocity_checks",
                type: "numeric(38,9)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "OutcomeMcDeltaPct1h",
                table: "v4_velocity_checks",
                type: "numeric(10,2)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OutcomeStatus1h",
                table: "v4_velocity_checks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_v4_velocity_checks_OutcomeStatus1h_CheckedAtUtc",
                table: "v4_velocity_checks",
                columns: new[] { "OutcomeStatus1h", "CheckedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_v4_velocity_checks_OutcomeStatus1h_CheckedAtUtc",
                table: "v4_velocity_checks");

            migrationBuilder.DropColumn(
                name: "MarketCapSolAtCheck",
                table: "v4_velocity_checks");

            migrationBuilder.DropColumn(
                name: "OutcomeMcDeltaPct1h",
                table: "v4_velocity_checks");

            migrationBuilder.DropColumn(
                name: "OutcomeStatus1h",
                table: "v4_velocity_checks");
        }
    }
}
