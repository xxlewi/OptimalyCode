using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWalletFunderEdges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "wallet_funder_edges",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    FundedWallet = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    FunderWallet = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AmountSol = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    FundedAtSlot = table.Column<long>(type: "bigint", nullable: true),
                    FundedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: true),
                    DiscoveredAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    Error = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wallet_funder_edges", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_wallet_funder_edges_FundedWallet",
                table: "wallet_funder_edges",
                column: "FundedWallet",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wallet_funder_edges_FunderWallet",
                table: "wallet_funder_edges",
                column: "FunderWallet");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wallet_funder_edges");
        }
    }
}
