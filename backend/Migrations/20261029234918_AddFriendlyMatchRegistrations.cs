using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Esportify.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddFriendlyMatchRegistrations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FriendlyMatchRegistrations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    FriendlyMatchId = table.Column<int>(type: "integer", nullable: false),
                    PlayerId = table.Column<string>(type: "text", nullable: false),
                    JoinedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FriendlyMatchRegistrations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FriendlyMatchRegistrations_AspNetUsers_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FriendlyMatchRegistrations_FriendlyMatches_FriendlyMatchId",
                        column: x => x.FriendlyMatchId,
                        principalTable: "FriendlyMatches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_FriendlyMatches_MaxPlayers",
                table: "FriendlyMatches",
                sql: "\"MaxPlayers\" BETWEEN 2 AND 128");

            migrationBuilder.CreateIndex(
                name: "IX_FriendlyMatchRegistrations_FriendlyMatchId_PlayerId",
                table: "FriendlyMatchRegistrations",
                columns: new[] { "FriendlyMatchId", "PlayerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FriendlyMatchRegistrations_PlayerId",
                table: "FriendlyMatchRegistrations",
                column: "PlayerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FriendlyMatchRegistrations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FriendlyMatches_MaxPlayers",
                table: "FriendlyMatches");
        }
    }
}
