using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPositionLatencyTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "BuyExecutedAtUtc",
                table: "positions",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DecisionAtUtc",
                table: "positions",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DetectedAtUtc",
                table: "positions",
                type: "timestamptz",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StrategyName",
                table: "positions",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "score");

            migrationBuilder.CreateIndex(
                name: "IX_positions_StrategyName",
                table: "positions",
                column: "StrategyName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_positions_StrategyName",
                table: "positions");

            migrationBuilder.DropColumn(
                name: "BuyExecutedAtUtc",
                table: "positions");

            migrationBuilder.DropColumn(
                name: "DecisionAtUtc",
                table: "positions");

            migrationBuilder.DropColumn(
                name: "DetectedAtUtc",
                table: "positions");

            migrationBuilder.DropColumn(
                name: "StrategyName",
                table: "positions");
        }
    }
}
