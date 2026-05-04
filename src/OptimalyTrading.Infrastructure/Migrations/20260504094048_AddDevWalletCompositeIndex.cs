using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDevWalletCompositeIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_pump_portal_create_events_TraderPublicKey_ReceivedAtUtc",
                table: "pump_portal_create_events",
                columns: new[] { "TraderPublicKey", "ReceivedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_pump_portal_create_events_TraderPublicKey_ReceivedAtUtc",
                table: "pump_portal_create_events");
        }
    }
}
