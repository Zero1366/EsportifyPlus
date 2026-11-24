using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Services;

public sealed record AccountRegistrationResult(
    bool Succeeded,
    bool ConfirmationEmailSent,
    IReadOnlyList<string> Errors);

public sealed class AccountRegistrationService
{
    private const int MaxPasswordLength = 1024;

    private readonly AppDbContext _db;
    private readonly UserManager<AppUser> _users;
    private readonly EmailConfirmationService _confirmation;
    private readonly ILogger<AccountRegistrationService>? _logger;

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

    private static AccountRegistrationResult Failure(string message)
    {
        return new AccountRegistrationResult(
            false,
            false,
            new[] { message });
    }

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