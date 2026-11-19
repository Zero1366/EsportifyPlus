using System.Security.Claims;
using Esportify.Api.Dtos;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Esportify.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private const string InvalidCredentialsMessage =
        "Identifiants incorrects.";

    private readonly UserManager<AppUser> _users;
    private readonly SignInManager<AppUser> _signInManager;

    public AuthController(
        UserManager<AppUser> users,
        SignInManager<AppUser> signInManager)
    {
        _users = users;
        _signInManager = signInManager;
    }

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

    [Authorize(Roles = "Admin")]
    [HttpGet("admin-test")]
    public IActionResult AdminTest()
    {
        return Ok(new
        {
            Message = "Accès administrateur autorisé."
        });
    }

    private IActionResult RejectInvalidCredentials()
    {
        return Unauthorized(new
        {
            Message = InvalidCredentialsMessage
        });
    }
}