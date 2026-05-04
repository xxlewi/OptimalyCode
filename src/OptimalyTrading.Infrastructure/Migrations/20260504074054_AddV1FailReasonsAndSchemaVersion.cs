using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddV1FailReasonsAndSchemaVersion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FailReasons",
                table: "v1_security_checks",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "IsToken2022",
                table: "v1_security_checks",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SchemaVersion",
                table: "pump_portal_create_events",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_v1_security_checks_FailReasons_CheckedAtUtc",
                table: "v1_security_checks",
                columns: new[] { "FailReasons", "CheckedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_v1_security_checks_FailReasons_CheckedAtUtc",
                table: "v1_security_checks");

            migrationBuilder.DropColumn(
                name: "FailReasons",
                table: "v1_security_checks");

            migrationBuilder.DropColumn(
                name: "IsToken2022",
                table: "v1_security_checks");

            migrationBuilder.DropColumn(
                name: "SchemaVersion",
                table: "pump_portal_create_events");
        }
    }
}
