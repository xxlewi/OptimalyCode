using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddNarrativeStates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "NarrativeCategory",
                table: "token_profiles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "NarrativeMultiplier",
                table: "token_profiles",
                type: "numeric(4,2)",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "Subtotal",
                table: "token_profiles",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "narrative_states",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    ComputedAtUtc = table.Column<DateTime>(type: "timestamptz", nullable: false),
                    Category = table.Column<int>(type: "integer", nullable: false),
                    Volume24hSol = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    VolumePrev24hSol = table.Column<decimal>(type: "numeric(38,9)", nullable: false),
                    TrendPct = table.Column<decimal>(type: "numeric(10,4)", nullable: false),
                    TokenCount24h = table.Column<int>(type: "integer", nullable: false),
                    PumpOutcomeCount24h = table.Column<int>(type: "integer", nullable: false),
                    Lifecycle = table.Column<int>(type: "integer", nullable: false),
                    IsDominant = table.Column<bool>(type: "boolean", nullable: false),
                    Multiplier = table.Column<decimal>(type: "numeric(4,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_narrative_states", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_narrative_states_Category_ComputedAtUtc",
                table: "narrative_states",
                columns: new[] { "Category", "ComputedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_narrative_states_ComputedAtUtc",
                table: "narrative_states",
                column: "ComputedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "narrative_states");

            migrationBuilder.DropColumn(
                name: "NarrativeCategory",
                table: "token_profiles");

            migrationBuilder.DropColumn(
                name: "NarrativeMultiplier",
                table: "token_profiles");

            migrationBuilder.DropColumn(
                name: "Subtotal",
                table: "token_profiles");
        }
    }
}
