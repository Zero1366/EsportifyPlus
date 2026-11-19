using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Esportify.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Tournaments_MaxPlayers",
                table: "Tournaments");

            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedAt",
                table: "Tournaments",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCompleted",
                table: "Tournaments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "TeamOneName",
                table: "Tournaments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeamOneScore",
                table: "Tournaments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TeamTwoName",
                table: "Tournaments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TeamTwoScore",
                table: "Tournaments",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Tournaments_CompletedResult",
                table: "Tournaments",
                sql: "(\"IsCompleted\" = FALSE AND \"TeamOneName\" IS NULL AND \"TeamTwoName\" IS NULL AND \"TeamOneScore\" IS NULL AND \"TeamTwoScore\" IS NULL AND \"CompletedAt\" IS NULL) OR (\"IsCompleted\" = TRUE AND \"TeamOneName\" IS NOT NULL AND length(btrim(\"TeamOneName\")) > 0 AND \"TeamTwoName\" IS NOT NULL AND length(btrim(\"TeamTwoName\")) > 0 AND \"TeamOneScore\" IS NOT NULL AND \"TeamTwoScore\" IS NOT NULL AND \"CompletedAt\" IS NOT NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Tournaments_MaxPlayers",
                table: "Tournaments",
                sql: "\"MaxPlayers\" BETWEEN 2 AND 128");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Tournaments_Scores",
                table: "Tournaments",
                sql: "(\"TeamOneScore\" IS NULL OR \"TeamOneScore\" >= 0) AND (\"TeamTwoScore\" IS NULL OR \"TeamTwoScore\" >= 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Tournaments_CompletedResult",
                table: "Tournaments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Tournaments_MaxPlayers",
                table: "Tournaments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Tournaments_Scores",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "CompletedAt",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "IsCompleted",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "TeamOneName",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "TeamOneScore",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "TeamTwoName",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "TeamTwoScore",
                table: "Tournaments");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Tournaments_MaxPlayers",
                table: "Tournaments",
                sql: "\"MaxPlayers\" BETWEEN 2 and 128");
        }
    }
}
