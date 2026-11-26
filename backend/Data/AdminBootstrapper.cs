using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Data;

/// <summary>Initialise le rôle administrateur pour un compte existant selon les contrôles de démarrage.</summary>
public static class AdminBootstrapper
{
    /// <summary>Opération : InitializeAsync (AdminBootstrapper).</summary>
    /// <param name="services">Paramètre services de type IServiceProvider.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfNull, GetRequiredService, CreateLogger, IsNullOrWhiteSpace, ThrowIfCancellationRequested, BeginTransactionAsync, ExecuteSqlRawAsync, NormalizeName, AnyAsync, Join, LogInformation, FindByEmailAsync, IsEmailConfirmedAsync, IsInRoleAsync.</remarks>
    public static async Task InitializeAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        var users = services.GetRequiredService<UserManager<AppUser>>();
        var db = services.GetRequiredService<AppDbContext>();
        var configuration = services.GetRequiredService<IConfiguration>();
        var logger = services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("AdminBootstrapper");

        var adminEmail = configuration["BootstrapAdmin:Email"]?.Trim();

        if (string.IsNullOrWhiteSpace(adminEmail))
        {
            throw new InvalidOperationException(
                "L'adresse du compte administrateur " +
                "est manquante dans la configuration.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        await using var transaction = await db.Database.BeginTransactionAsync(
            cancellationToken);

        // Sérialiser les promotions du premier administrateur.
        await db.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(53123, 1)",
            cancellationToken);

        cancellationToken.ThrowIfCancellationRequested();

        // Vérifier l'existence sans charger tous les comptes administrateurs.
        var normalizedAdminRole = users.NormalizeName("Admin");
        var adminExists = await db.UserRoles
            .Join(
                db.Roles,
                userRole => userRole.RoleId,
                role => role.Id,
                (userRole, role) => role.NormalizedName)
            .AnyAsync(name => name == normalizedAdminRole, cancellationToken);

        if (adminExists)
        {
            logger.LogInformation(
                "Un administrateur existe déjà. " +
                "Aucune nouvelle promotion effectuée.");

            return;
        }

        // Le compte existe déjà et doit être confirmé avant sa promotion.
        var admin = await users.FindByEmailAsync(adminEmail);

        if (admin is null)
        {
            throw new InvalidOperationException(
                "Le compte à promouvoir est introuvable.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        if (!await users.IsEmailConfirmedAsync(admin))
        {
            throw new InvalidOperationException(
                "L'adresse e-mail du compte à promouvoir " +
                "doit être confirmée.");
        }

        if (!await users.IsInRoleAsync(admin, "Player"))
        {
            throw new InvalidOperationException(
                "Le compte à promouvoir doit posséder " +
                "le rôle Player.");
        }

        if (await users.IsLockedOutAsync(admin))
        {
            throw new InvalidOperationException(
                "Un compte verrouillé ne peut pas " +
                "être promu administrateur.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var addResult = await users.AddToRoleAsync(admin, "Admin");
        EnsureIdentitySuccess(
            addResult,
            "L'attribution du rôle Admin a échoué.");

        var removeResult = await users.RemoveFromRoleAsync(admin, "Player");
        EnsureIdentitySuccess(
            removeResult,
            "Le retrait du rôle Player a échoué.");

        // Forcer la réévaluation des sessions après changement des rôles.
        var stampResult = await users.UpdateSecurityStampAsync(admin);
        EnsureIdentitySuccess(
            stampResult,
            "La mise à jour du SecurityStamp a échoué.");

        cancellationToken.ThrowIfCancellationRequested();

        await transaction.CommitAsync(cancellationToken);

        logger.LogWarning(
            "Premier administrateur initialisé. " +
            "Le rôle Player a été retiré.");
    }

    /// <summary>Opération : EnsureIdentitySuccess (AdminBootstrapper).</summary>
    /// <param name="result">Paramètre result de type IdentityResult.</param>
    /// <param name="message">Paramètre message de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Join, Select.</remarks>
    private static void EnsureIdentitySuccess(
        IdentityResult result,
        string message)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errorCodes = string.Join(
            ", ",
            result.Errors.Select(error => error.Code));

        throw new InvalidOperationException(
            $"{message} Codes Identity : {errorCodes}");
    }
}