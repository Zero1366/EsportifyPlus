using System.Security.Claims;
using Esportify.Api.Dtos;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Esportify.Api.Controllers;

/// <summary>Expose la connexion, la déconnexion et la consultation du profil authentifié.</summary>
/// <remarks>Attributs déclarés : ApiController ; Route("api/auth"). Types de base ou interfaces : ControllerBase.</remarks>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    /// <summary>Message uniforme de refus de connexion, sans indiquer si le compte existe.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string InvalidCredentialsMessage =
        "Identifiants incorrects.";

    /// <summary>Champ _users de type UserManager&lt;AppUser&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly UserManager<AppUser> _users;
    /// <summary>Champ _signInManager de type SignInManager&lt;AppUser&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly SignInManager<AppUser> _signInManager;

    /// <summary>Initialise une instance de AuthController avec les dépendances indiquées par la signature.</summary>
    /// <param name="users">Paramètre users de type UserManager&lt;AppUser&gt;.</param>
    /// <param name="signInManager">Paramètre signInManager de type SignInManager&lt;AppUser&gt;.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AuthController(
        UserManager<AppUser> users,
        SignInManager<AppUser> signInManager)
    {
        _users = users;
        _signInManager = signInManager;
    }

    /// <summary>Vérifie les identifiants et le verrouillage du compte, puis demande à Identity une connexion non persistante avec verrouillage sur échec.</summary>
    /// <param name="request">Données de la requête (LoginRequest).</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpPost("Login") ; EnableRateLimiting("Login") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : ThrowIfCancellationRequested, IsNullOrWhiteSpace, RejectInvalidCredentials, Trim, FindByEmailAsync, IsLockedOutAsync, SetLockoutEnabledAsync, PasswordSignInAsync, Ok.</remarks>
    [HttpPost("Login")]
    [EnableRateLimiting("Login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (request is null ||
            string.IsNullOrWhiteSpace(request.Email) ||
            string.IsNullOrWhiteSpace(request.Password))
        {
            return RejectInvalidCredentials();
        }

        var email = request.Email.Trim();

        if (email.Length > 256)
        {
            return RejectInvalidCredentials();
        }

        var user = await _users.FindByEmailAsync(email);

        cancellationToken.ThrowIfCancellationRequested();

        if (user is null)
        {
            return RejectInvalidCredentials();
        }

        // Vérifier explicitement les comptes verrouillés,
        // notamment après une suspension administrative.
        if (await _users.IsLockedOutAsync(user))
        {
            return RejectInvalidCredentials();
        }

        // Conserver le mécanisme de protection Identity
        // contre les tentatives répétées.
        if (!user.LockoutEnabled)
        {
            var lockoutResult =
                await _users.SetLockoutEnabledAsync(
                    user,
                    true);

            if (!lockoutResult.Succeeded)
            {
                return RejectInvalidCredentials();
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        var result = await _signInManager.PasswordSignInAsync(
            user,
            request.Password,
            isPersistent: false,
            lockoutOnFailure: true);

        if (!result.Succeeded)
        {
            return RejectInvalidCredentials();
        }

        return Ok(new
        {
            Message = "Connexion réussie."
        });
    }

    /// <summary>Demande à ASP.NET Core Identity de fermer la session et retourne une réponse de succès.</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : Authorize ; HttpPost("logout") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : SignOutAsync, Ok.</remarks>
    [Authorize]
    [HttpPost("logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();

        return Ok(new
        {
            Message = "Déconnexion réussie."
        });
    }

    /// <summary>Retourne les informations et rôles du compte authentifié si ce compte est disponible.</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : Authorize ; HttpGet("me"). Appels observés dans la syntaxe : ThrowIfCancellationRequested, FindFirstValue, IsNullOrWhiteSpace, Unauthorized, FindByIdAsync, IsLockedOutAsync, GetRolesAsync, Ok.</remarks>
    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var user = await _users.FindByIdAsync(userId);

        cancellationToken.ThrowIfCancellationRequested();

        if (user is null)
        {
            return Unauthorized();
        }

        // Ne pas présenter le profil comme accessible
        // lorsque le compte est suspendu ou verrouillé.
        if (await _users.IsLockedOutAsync(user))
        {
            return Unauthorized(new
            {
                Message = "Ce compte est temporairement indisponible."
            });
        }

        var roles = await _users.GetRolesAsync(user);

        cancellationToken.ThrowIfCancellationRequested();

        return Ok(new
        {
            user.DisplayName,
            user.Email,
            Roles = roles
        });
    }

    /// <summary>Retourne une réponse de succès sur une route réservée au rôle Admin.</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Authorize(Roles = "Admin") ; HttpGet("admin-test"). Appels observés dans la syntaxe : Ok.</remarks>
    [Authorize(Roles = "Admin")]
    [HttpGet("admin-test")]
    public IActionResult AdminTest()
    {
        return Ok(new
        {
            Message = "Accès administrateur autorisé."
        });
    }

    /// <summary>Retourne une réponse HTTP 401 avec un message uniforme pour les identifiants invalides.</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Unauthorized.</remarks>
    private IActionResult RejectInvalidCredentials()
    {
        return Unauthorized(new
        {
            Message = InvalidCredentialsMessage
        });
    }
}