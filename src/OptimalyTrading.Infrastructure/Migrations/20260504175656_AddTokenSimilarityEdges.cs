using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTokenSimilarityEdges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "token_similarity_edges",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    TokenA = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    TokenB = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    SharedBuyersCount = table.Column<int>(type: "integer", nullable: false),
                    UnionBuyersCount = table.Column<int>(type: "integer", nullable: false),
                    JaccardSimilarity = table.Column<decimal>(type: "numeric(5,4)", nullable: false),
                    TokenAOutcome = table.Column<int>(type: "integer", nullable: false),
                    TokenBOutcome = table.Column<int>(type: "integer", nullable: false),
                    LastUpdatedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_token_similarity_edges", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_token_similarity_edges_JaccardSimilarity",
                table: "token_similarity_edges",
                column: "JaccardSimilarity");

            migrationBuilder.CreateIndex(
                name: "IX_token_similarity_edges_TokenA",
                table: "token_similarity_edges",
                column: "TokenA");

            migrationBuilder.CreateIndex(
                name: "IX_token_similarity_edges_TokenA_TokenB",
                table: "token_similarity_edges",
                columns: new[] { "TokenA", "TokenB" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_token_similarity_edges_TokenAOutcome_TokenBOutcome",
                table: "token_similarity_edges",
                columns: new[] { "TokenAOutcome", "TokenBOutcome" });

            migrationBuilder.CreateIndex(
                name: "IX_token_similarity_edges_TokenB",
                table: "token_similarity_edges",
                column: "TokenB");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "token_similarity_edges");
        }
    }
}
