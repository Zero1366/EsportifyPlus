
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Esportify.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentQuickMode : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Identifier explicitement les tournois rapides.
            // Les tournois existants restent en mode classique.
            migrationBuilder.AddColumn<bool>(
                name: "IsQuickMode",
                table: "Tournaments",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Date réelle du lancement de la simulation rapide.
            // NULL pour les tournois classiques.
            migrationBuilder.AddColumn<DateTime>(
                name: "QuickStartDate",
                table: "Tournaments",
                type: "timestamp with time zone",
                nullable: true);

            // La colonne IsQuick existe déjà dans certaines bases.
            // Ne l'ajouter que si elle est absente.
            migrationBuilder.Sql(
                """
                DO $$
                BEGIN
                    IF NOT EXISTS (
                        SELECT 1
                        FROM information_schema.columns
                        WHERE table_schema = 'public'
                          AND table_name = 'CommunityEvents'
                          AND column_name = 'IsQuick'
                    ) THEN
                        ALTER TABLE public."CommunityEvents"
                        ADD COLUMN "IsQuick" boolean NOT NULL DEFAULT FALSE;
                    END IF;
                END
                $$;
                """);

            // Cohérence du mode rapide.
            migrationBuilder.AddCheckConstraint(
                name: "CK_Tournaments_QuickMode",
                table: "Tournaments",
                sql:
                    "(\"IsQuickMode\" = FALSE " +
                    "AND \"QuickStartDate\" IS NULL) " +
                    "OR " +
                    "(\"IsQuickMode\" = TRUE " +
                    "AND \"IsOfficial\" = TRUE " +
                    "AND \"IsSimulated\" = TRUE " +
                    "AND \"QuickStartDate\" IS NOT NULL " +
                    "AND \"StartDate\" > \"QuickStartDate\")");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Supprimer uniquement les éléments propres
            // au mode rapide des tournois.
            migrationBuilder.DropCheckConstraint(
                name: "CK_Tournaments_QuickMode",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "IsQuickMode",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "QuickStartDate",
                table: "Tournaments");

            // Ne pas supprimer CommunityEvents.IsQuick :
            // cette colonne pouvait exister avant la migration.
        }
    }
}
