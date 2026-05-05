using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OptimalyTrading.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddClusterPumpHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ClusterPumpHistoryScore",
                table: "token_profiles",
                type: "integer",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClusterPumpHistoryScore",
                table: "token_profiles");
        }
    }
}
