using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Esportify.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddEventParticipationAndActivity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "CommunityEvents",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Classic");

            migrationBuilder.CreateTable(
                name: "CommunityEventActivities",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CommunityEventId = table.Column<int>(type: "integer", nullable: false),
                    SequenceNumber = table.Column<long>(type: "bigint", nullable: false),
                    ActivityType = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    Description = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityEventActivities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunityEventActivities_CommunityEvents_CommunityEventId",
                        column: x => x.CommunityEventId,
                        principalTable: "CommunityEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CommunityEventRegistrations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    CommunityEventId = table.Column<int>(type: "integer", nullable: false),
                    PlayerId = table.Column<string>(type: "text", nullable: false),
                    RegisteredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CommunityEventRegistrations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CommunityEventRegistrations_AspNetUsers_PlayerId",
                        column: x => x.PlayerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CommunityEventRegistrations_CommunityEvents_CommunityEventId",
                        column: x => x.CommunityEventId,
                        principalTable: "CommunityEvents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_CommunityEvents_Category",
                table: "CommunityEvents",
                sql: "\"Category\" IN ('Classic', 'Charity')");

            migrationBuilder.CreateIndex(
                name: "IX_CommunityEventActivities_CommunityEventId_OccurredAt",
                table: "CommunityEventActivities",
                columns: new[] { "CommunityEventId", "OccurredAt" });

            migrationBuilder.CreateIndex(
                name: "IX_CommunityEventActivities_CommunityEventId_SequenceNumber",
                table: "CommunityEventActivities",
                columns: new[] { "CommunityEventId", "SequenceNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunityEventRegistrations_CommunityEventId_PlayerId",
                table: "CommunityEventRegistrations",
                columns: new[] { "CommunityEventId", "PlayerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CommunityEventRegistrations_PlayerId",
                table: "CommunityEventRegistrations",
                column: "PlayerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CommunityEventActivities");

            migrationBuilder.DropTable(
                name: "CommunityEventRegistrations");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CommunityEvents_Category",
                table: "CommunityEvents");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "CommunityEvents");
        }
    }
}
