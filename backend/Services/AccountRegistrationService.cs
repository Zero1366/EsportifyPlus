using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Services;

/// <summary>Type d’enregistrement AccountRegistrationResult.</summary>
/// <param name="Succeeded">Paramètre Succeeded de type bool.</param>
/// <param name="ConfirmationEmailSent">Paramètre ConfirmationEmailSent de type bool.</param>
/// <param name="Errors">Paramètre Errors de type IReadOnlyList&lt;string&gt;.</param>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public sealed record AccountRegistrationResult(
    bool Succeeded,
    bool ConfirmationEmailSent,
    IReadOnlyList<string> Errors);

/// <summary>Gère la création d’un compte joueur et la demande de confirmation de l’adresse électronique.</summary>
public sealed class AccountRegistrationService
{
    /// <summary>Constante MaxPasswordLength de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 1024.</remarks>
    private const int MaxPasswordLength = 1024;

    /// <summary>Champ _db de type AppDbContext.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AppDbContext _db;
    /// <summary>Champ _users de type UserManager&lt;AppUser&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly UserManager<AppUser> _users;
    /// <summary>Champ _confirmation de type EmailConfirmationService.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly EmailConfirmationService _confirmation;
    /// <summary>Champ _logger de type ILogger&lt;AccountRegistrationService&gt;?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly ILogger<AccountRegistrationService>? _logger;

    /// <summary>Initialise une instance de AccountRegistrationService avec les dépendances indiquées par la signature.</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <param name="users">Paramètre users de type UserManager&lt;AppUser&gt;.</param>
    /// <param name="confirmation">Paramètre confirmation de type EmailConfirmationService.</param>
    /// <param name="logger">Paramètre logger de type ILogger&lt;AccountRegistrationService&gt;?.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AccountRegistrationService(
        AppDbContext db,
        UserManager<AppUser> users,
        EmailConfirmationService confirmation,
        ILogger<AccountRegistrationService>? logger = null)
    {
        _db = db;
        _users = users;
        _confirmation = confirmation;
        _logger = logger;
    }

    /// <summary>Opération : RegisterPlayerAsync (AccountRegistrationService).</summary>
    /// <param name="email">Paramètre email de type string.</param>
    /// <param name="displayName">Paramètre displayName de type string.</param>
    /// <param name="password">Paramètre password de type string.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;AccountRegistrationResult&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, IsNullOrWhiteSpace, Failure, Trim, BeginTransactionAsync, CreateAsync, RollbackAsync, IdentityFailure, AddToRoleAsync, CommitAsync, SendAsync, Empty. Statuts référencés : ConfirmationEmailStatus.Sent.</remarks>
    public async Task<AccountRegistrationResult> RegisterPlayerAsync(
        string email,
        string displayName,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(email))
        {
            return Failure("L'adresse e-mail est obligatoire.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            return Failure("Le pseudonyme est obligatoire.");
        }

        if (string.IsNullOrWhiteSpace(password))
        {
            return Failure("Le mot de passe est obligatoire.");
        }

        if (password.Length > MaxPasswordLength)
        {
            return Failure("Le mot de passe est trop long.");
        }

        var normalizedEmail = email.Trim();
        var normalizedDisplayName = displayName.Trim();

        var user = new AppUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            DisplayName = normalizedDisplayName,
            EmailConfirmed = false,
            LockoutEnabled = true
        };

        await using (var transaction = await _db.Database
            .BeginTransactionAsync(cancellationToken))
        {
            var createResult = await _users.CreateAsync(
                user,
                password);

            if (!createResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);

                return IdentityFailure(createResult);
            }

            var roleResult = await _users.AddToRoleAsync(
                user,
                "Player");

            if (!roleResult.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);

                return IdentityFailure(roleResult);
            }

            await transaction.CommitAsync(cancellationToken);
        }

        try
        {
            var emailStatus = await _confirmation.SendAsync(
                user,
                cancellationToken);

            return new AccountRegistrationResult(
                true,
                emailStatus == ConfirmationEmailStatus.Sent,
                Array.Empty<string>());
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger?.LogError(
                exception,
                "L'envoi de l'e-mail de confirmation a échoué après la création du compte.");

            return new AccountRegistrationResult(
                true,
                false,
                Array.Empty<string>());
        }
    }

    /// <summary>Opération : Failure (AccountRegistrationService).</summary>
    /// <param name="message">Paramètre message de type string.</param>
    /// <returns>Résultat de type AccountRegistrationResult.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static AccountRegistrationResult Failure(string message)
    {
        return new AccountRegistrationResult(
            false,
            false,
            new[] { message });
    }

    /// <summary>Opération : IdentityFailure (AccountRegistrationService).</summary>
    /// <param name="result">Paramètre result de type IdentityResult.</param>
    /// <returns>Résultat de type AccountRegistrationResult.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToArray, Select.</remarks>
    private static AccountRegistrationResult IdentityFailure(
        IdentityResult result)
    {
        return new AccountRegistrationResult(
            false,
            false,
            result.Errors
                .Select(error => error.Description)
                .ToArray());
    }
}