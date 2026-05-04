using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTokenHolderSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "token_holder_snapshots",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    SnapshotAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    Mint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    Rank = table.Column<int>(type: "integer", nullable: false),
                    TokenAccountAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    OwnerAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    UiAmount = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    PercentOfSupply = table.Column<decimal>(type: "numeric(5,2)", nullable: false),
                    HolderCategory = table.Column<int>(type: "integer", nullable: false),
                    IsDeveloperWallet = table.Column<bool>(type: "boolean", nullable: false),
                    IsBondingCurve = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_token_holder_snapshots", x => new { x.Id, x.SnapshotAtUtc });
                });

            migrationBuilder.CreateIndex(
                name: "IX_token_holder_snapshots_HolderCategory_SnapshotAtUtc",
                table: "token_holder_snapshots",
                columns: new[] { "HolderCategory", "SnapshotAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_token_holder_snapshots_Mint_SnapshotAtUtc",
                table: "token_holder_snapshots",
                columns: new[] { "Mint", "SnapshotAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_token_holder_snapshots_OwnerAddress_SnapshotAtUtc",
                table: "token_holder_snapshots",
                columns: new[] { "OwnerAddress", "SnapshotAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_token_holder_snapshots_SnapshotAtUtc",
                table: "token_holder_snapshots",
                column: "SnapshotAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "token_holder_snapshots");
        }
    }
}
