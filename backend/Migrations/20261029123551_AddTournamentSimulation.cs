using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Esportify.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentSimulation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsSimulated",
                table: "Tournaments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "SimulatedPlayersCount",
                table: "Tournaments",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Tournaments_SimulatedPlayers",
                table: "Tournaments",
                sql: "\"SimulatedPlayersCount\" >= 0 AND \"SimulatedPlayersCount\" <= \"MaxPlayers\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Tournaments_SimulatedPlayers",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "IsSimulated",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "SimulatedPlayersCount",
                table: "Tournaments");
        }
    }
}
