using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddV6SocialChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "v6_social_checks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    CheckedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    Mint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TwitterUrl = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    TelegramUrl = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    WebsiteUrl = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Labels = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    HasDexScreenerPair = table.Column<bool>(type: "boolean", nullable: false),
                    Volume24hUsd = table.Column<decimal>(type: "numeric(38,2)", nullable: true),
                    Score = table.Column<int>(type: "integer", nullable: false),
                    Signal = table.Column<int>(type: "integer", nullable: false),
                    Notes = table.Column<string>(type: "character varying(512)", maxLength: 512, nullable: true),
                    DurationMs = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_v6_social_checks", x => new { x.Id, x.CheckedAtUtc });
                });

            migrationBuilder.CreateIndex(
                name: "IX_v6_social_checks_Mint",
                table: "v6_social_checks",
                column: "Mint");

            migrationBuilder.CreateIndex(
                name: "IX_v6_social_checks_Mint_CheckedAtUtc",
                table: "v6_social_checks",
                columns: new[] { "Mint", "CheckedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_v6_social_checks_Score",
                table: "v6_social_checks",
                column: "Score");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "v6_social_checks");
        }
    }
}
