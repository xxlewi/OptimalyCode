using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ConvertToHypertable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_pump_portal_create_events",
                table: "pump_portal_create_events");

            migrationBuilder.DropIndex(
                name: "IX_pump_portal_create_events_Signature",
                table: "pump_portal_create_events");

            migrationBuilder.AddPrimaryKey(
                name: "PK_pump_portal_create_events",
                table: "pump_portal_create_events",
                columns: new[] { "Id", "ReceivedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_pump_portal_create_events_Signature_ReceivedAtUtc",
                table: "pump_portal_create_events",
                columns: new[] { "Signature", "ReceivedAtUtc" },
                unique: true);

            // TimescaleDB extension a hypertable convert
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS timescaledb;");

            migrationBuilder.Sql(@"
                SELECT create_hypertable(
                    'pump_portal_create_events',
                    'ReceivedAtUtc',
                    chunk_time_interval => INTERVAL '1 day',
                    migrate_data => true,
                    if_not_exists => true
                );
            ");

            // Compression policy: starší než 7 dnů → komprimovat (10-100× úspora místa)
            migrationBuilder.Sql(@"
                ALTER TABLE pump_portal_create_events SET (
                    timescaledb.compress,
                    timescaledb.compress_segmentby = '""Mint""',
                    timescaledb.compress_orderby = '""ReceivedAtUtc"" DESC'
                );
            ");

            migrationBuilder.Sql(
                "SELECT add_compression_policy('pump_portal_create_events', INTERVAL '7 days', if_not_exists => true);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Hypertable nelze "vrátit" zpět na regular table — drop policy a smazat by znamenalo data loss.
            // Down necháváme bez konverze; další migrace down vrátí PK + index.
            migrationBuilder.Sql(
                "SELECT remove_compression_policy('pump_portal_create_events', if_exists => true);");

            migrationBuilder.DropPrimaryKey(
                name: "PK_pump_portal_create_events",
                table: "pump_portal_create_events");

            migrationBuilder.DropIndex(
                name: "IX_pump_portal_create_events_Signature_ReceivedAtUtc",
                table: "pump_portal_create_events");

            migrationBuilder.AddPrimaryKey(
                name: "PK_pump_portal_create_events",
                table: "pump_portal_create_events",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_pump_portal_create_events_Signature",
                table: "pump_portal_create_events",
                column: "Signature",
                unique: true);
        }
    }
}
