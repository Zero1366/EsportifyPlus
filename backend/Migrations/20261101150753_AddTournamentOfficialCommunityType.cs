using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Esportify.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentOfficialCommunityType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsOfficial",
                table: "Tournaments",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Tournaments_SimulationOfficial",
                table: "Tournaments",
                sql: "NOT \"IsSimulated\" OR \"IsOfficial\"");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Tournaments_SimulationOfficial",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "IsOfficial",
                table: "Tournaments");
        }
    }
}
