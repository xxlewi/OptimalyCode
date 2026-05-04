using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "pump_portal_create_events",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    ReceivedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    Signature = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Mint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TraderPublicKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TxType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    InitialBuy = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    SolAmount = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    BondingCurveKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    VTokensInBondingCurve = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    VSolInBondingCurve = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    MarketCapSol = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    Symbol = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Uri = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: false),
                    IsMayhemMode = table.Column<bool>(type: "boolean", nullable: false),
                    Pool = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    RawJson = table.Column<string>(type: "jsonb", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pump_portal_create_events", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_pump_portal_create_events_Mint",
                table: "pump_portal_create_events",
                column: "Mint");

            migrationBuilder.CreateIndex(
                name: "IX_pump_portal_create_events_ReceivedAtUtc",
                table: "pump_portal_create_events",
                column: "ReceivedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_pump_portal_create_events_Signature",
                table: "pump_portal_create_events",
                column: "Signature",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pump_portal_create_events_TraderPublicKey",
                table: "pump_portal_create_events",
                column: "TraderPublicKey");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "pump_portal_create_events");
        }
    }
}
