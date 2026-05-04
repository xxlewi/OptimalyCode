using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddV1SecurityChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "v1_security_checks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    CheckedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    Mint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    BondingCurveKey = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    MintAuthorityDisabled = table.Column<bool>(type: "boolean", nullable: false),
                    FreezeAuthorityDisabled = table.Column<bool>(type: "boolean", nullable: false),
                    BondingCurveOk = table.Column<bool>(type: "boolean", nullable: false),
                    PassedV1 = table.Column<bool>(type: "boolean", nullable: false),
                    Notes = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    DurationMs = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_v1_security_checks", x => new { x.Id, x.CheckedAtUtc });
                });

            migrationBuilder.CreateIndex(
                name: "IX_v1_security_checks_CheckedAtUtc",
                table: "v1_security_checks",
                column: "CheckedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_v1_security_checks_Mint",
                table: "v1_security_checks",
                column: "Mint");

            migrationBuilder.CreateIndex(
                name: "IX_v1_security_checks_PassedV1_CheckedAtUtc",
                table: "v1_security_checks",
                columns: new[] { "PassedV1", "CheckedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "v1_security_checks");
        }
    }
}
