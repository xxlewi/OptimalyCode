using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTokenProfileV6 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "V6HasTelegram",
                table: "token_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "V6HasTwitter",
                table: "token_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "V6HasWebsite",
                table: "token_profiles",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "V6Score",
                table: "token_profiles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "V6Signal",
                table: "token_profiles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "V6Volume24hUsd",
                table: "token_profiles",
                type: "numeric(38,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "V6HasTelegram",
                table: "token_profiles");

            migrationBuilder.DropColumn(
                name: "V6HasTwitter",
                table: "token_profiles");

            migrationBuilder.DropColumn(
                name: "V6HasWebsite",
                table: "token_profiles");

            migrationBuilder.DropColumn(
                name: "V6Score",
                table: "token_profiles");

            migrationBuilder.DropColumn(
                name: "V6Signal",
                table: "token_profiles");

            migrationBuilder.DropColumn(
                name: "V6Volume24hUsd",
                table: "token_profiles");
        }
    }
}
