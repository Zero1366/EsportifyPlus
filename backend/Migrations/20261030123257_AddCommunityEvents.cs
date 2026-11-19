using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Esportify.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddCommunityEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CommunityEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    StartDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    EndDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsOfficial = table.Column<bool>(type: "boolean", nullable: false),
                    IsSimulated = table.Column<bool>(type: "boolean", nullable: false),
                    CreatorId = table.Column<string>(type: "text", nullable: false),
                    CharityCause = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    DonationGoal = table.Column<decimal>(type: "numeric", nullable: false),
                    SimulatedDonations = table.Column<decimal>(type: "numeric", nullable: false),
                    SimulatedPlayersCount = table.Column<int>(type: "integer", nullable: false),
                    SimulatedGamesCount = table.Column<int>(type: "integer", nullable: false),
                    IsCompleted = table.Column<bool>(type: "boolean", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityEvents", x => x.Id);
                    table.CheckConstraint("CK_CommunityEvents_Completion", "(\"IsCompleted\" = TRUE AND \"CompletedAt\" IS NOT NULL) OR (\"IsCompleted\" = FALSE AND \"CompletedAt\" IS NULL)");
                    table.CheckConstraint("CK_CommunityEvents_Counters", "\"SimulatedPlayersCount\" >= 0 AND \"SimulatedGamesCount\" >= 0");
                    table.CheckConstraint("CK_CommunityEvents_Dates", "\"EndDate\" > \"StartDate\"");
                    table.CheckConstraint("CK_CommunityEvents_Donations", "\"DonationGoal\" >= 0 AND \"SimulatedDonations\" >= 0");
                    table.CheckConstraint("CK_CommunityEvents_Simulation", "NOT \"IsSimulated\" OR \"IsOfficial\"");
                    table.ForeignKey(
                        name: "FK_CommunityEvents_AspNetUsers_CreatorId",
                        column: x => x.CreatorId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityEvents_CreatorId",
                table: "CommunityEvents",
                column: "CreatorId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CommunityEvents");
        }
    }
}
