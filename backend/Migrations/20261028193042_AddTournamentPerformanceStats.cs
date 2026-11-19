using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Esportify.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentPerformanceStats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MatchDurationMinutes",
                table: "Tournaments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MvpPlayerName",
                table: "Tournaments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RoundsPlayed",
                table: "Tournaments",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MatchDurationMinutes",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "MvpPlayerName",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "RoundsPlayed",
                table: "Tournaments");
        }
    }
}
