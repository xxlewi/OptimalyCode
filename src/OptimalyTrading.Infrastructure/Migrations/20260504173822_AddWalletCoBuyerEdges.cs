using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddWalletCoBuyerEdges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "wallet_co_buyer_edges",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    WalletA = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    WalletB = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SharedTokensCount = table.Column<int>(type: "integer", nullable: false),
                    SharedWinningTokensCount = table.Column<int>(type: "integer", nullable: false),
                    LastUpdatedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_wallet_co_buyer_edges", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_wallet_co_buyer_edges_SharedTokensCount",
                table: "wallet_co_buyer_edges",
                column: "SharedTokensCount");

            migrationBuilder.CreateIndex(
                name: "IX_wallet_co_buyer_edges_SharedWinningTokensCount",
                table: "wallet_co_buyer_edges",
                column: "SharedWinningTokensCount");

            migrationBuilder.CreateIndex(
                name: "IX_wallet_co_buyer_edges_WalletA",
                table: "wallet_co_buyer_edges",
                column: "WalletA");

            migrationBuilder.CreateIndex(
                name: "IX_wallet_co_buyer_edges_WalletA_WalletB",
                table: "wallet_co_buyer_edges",
                columns: new[] { "WalletA", "WalletB" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_wallet_co_buyer_edges_WalletB",
                table: "wallet_co_buyer_edges",
                column: "WalletB");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "wallet_co_buyer_edges");
        }
    }
}
