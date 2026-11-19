using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Esportify.Api.Migrations
{
    /// <inheritdoc />
    public partial class RenameOrganizerToAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tournaments_AspNetUsers_OrganizerId",
                table: "Tournaments");

            migrationBuilder.RenameColumn(
                name: "OrganizerId",
                table: "Tournaments",
                newName: "AdminId");

            migrationBuilder.RenameIndex(
                name: "IX_Tournaments_OrganizerId",
                table: "Tournaments",
                newName: "IX_Tournaments_AdminId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tournaments_AspNetUsers_AdminId",
                table: "Tournaments",
                column: "AdminId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tournaments_AspNetUsers_AdminId",
                table: "Tournaments");

            migrationBuilder.RenameColumn(
                name: "AdminId",
                table: "Tournaments",
                newName: "OrganizerId");

            migrationBuilder.RenameIndex(
                name: "IX_Tournaments_AdminId",
                table: "Tournaments",
                newName: "IX_Tournaments_OrganizerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tournaments_AspNetUsers_OrganizerId",
                table: "Tournaments",
                column: "OrganizerId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
