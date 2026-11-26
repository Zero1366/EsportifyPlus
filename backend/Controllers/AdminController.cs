using System.Data;
using System.Security.Claims;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Controllers;

/// <summary>Expose les opérations administratives de consultation, suspension, réactivation et suppression des comptes.</summary>
/// <remarks>Attributs déclarés : ApiController ; Route("api/admin") ; Authorize(Roles = "Admin"). Types de base ou interfaces : ControllerBase.</remarks>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    /// <summary>Taille de page par défaut de la liste des comptes : 150.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 150.</remarks>
    private const int DefaultPageSize = 150;
    /// <summary>Plafond de comptes par page et de la route historique non paginée : 300.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 300.</remarks>
    private const int MaximumPageSize = 300;
    /// <summary>Longueur maximale de la recherche dans les comptes : 100 caractères.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 100.</remarks>
    private const int MaximumSearchLength = 100;
    /// <summary>Durée de suspension administrative d’un compte joueur : sept jours.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 7.</remarks>
    private const int SuspensionDays = 7;
    /// <summary>Nom du rôle Identity administrateur.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string AdminRole = "Admin";
    /// <summary>Nom du rôle Identity joueur.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string PlayerRole = "Player";
    /// <summary>Message de réponse utilisé lorsque le compte recherché est introuvable.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string UserNotFoundMessage = "Utilisateur introuvable.";
    /// <summary>Message de validation utilisé lorsque l’identifiant du compte est absent.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string UserIdRequiredMessage = "Identifiant utilisateur obligatoire.";

    /// <summary>Champ _users de type UserManager&lt;AppUser&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly UserManager<AppUser> _users;
    /// <summary>Champ _db de type AppDbContext.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AppDbContext _db;

    /// <summary>Initialise une instance de AdminController avec les dépendances indiquées par la signature.</summary>
    /// <param name="users">Paramètre users de type UserManager&lt;AppUser&gt;.</param>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AdminController(
        UserManager<AppUser> users,
        AppDbContext db)
    {
        _users = users;
        _db = db;
    }

    // Route historique : réponse tableau conservée pour les petits jeux de données.
    // Au-delà du plafond, imposer explicitement la route paginée :
    // ne jamais tronquer silencieusement la liste des comptes.
    /// <summary>Liste les comptes sans pagination jusqu’au plafond de 300 et refuse une liste plus grande.</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpGet("users"). Appels observés dans la syntaxe : ToListAsync, Take, ThenBy, OrderBy, AsNoTracking, Conflict, BuildUserListAsync, Ok.</remarks>
    [HttpGet("users")]
    public async Task<IActionResult> GetUsers(
        CancellationToken cancellationToken)
    {
        var users = await _users.Users
            .AsNoTracking()
            .OrderBy(user => user.Email)
            .ThenBy(user => user.Id)
            .Take(MaximumPageSize + 1)
            .ToListAsync(cancellationToken);

        if (users.Count > MaximumPageSize)
        {
            return Conflict(new
            {
                Message = "La liste dépasse 300 comptes. Utilisez " +
                          "/api/admin/users/paged pour accéder à tous les résultats."
            });
        }

        var result = await BuildUserListAsync(users, cancellationToken);
        return Ok(result);
    }

    // Liste paginée utilisée par l’interface d’administration.
    /// <summary>Recherche et pagine les comptes avec validation de la taille de page, de la recherche et du décalage.</summary>
    /// <param name="search">Paramètre search de type string?.</param>
    /// <param name="page">Paramètre page de type int.</param>
    /// <param name="pageSize">Paramètre pageSize de type int.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpGet("users/paged"). Appels observés dans la syntaxe : BadRequest, AsNoTracking, IsNullOrWhiteSpace, Replace, Where, ILike, CountAsync, ToListAsync, Take, Skip, ThenBy, OrderBy, BuildUserListAsync, Ok.</remarks>
    [HttpGet("users/paged")]
    public async Task<IActionResult> GetPagedUsers(
        [FromQuery] string? search,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        if (page < 1 ||
            pageSize < 1 ||
            pageSize > MaximumPageSize)
        {
            return BadRequest(new
            {
                Message = "Les paramètres de pagination sont invalides."
            });
        }

        search = search?.Trim();

        if (search?.Length > MaximumSearchLength)
        {
            return BadRequest(new
            {
                Message = "La recherche ne peut pas dépasser 100 caractères."
            });
        }

        IQueryable<AppUser> query =
            _users.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var escaped = search
                .Replace("\\", "\\\\", StringComparison.Ordinal)
                .Replace("%", "\\%", StringComparison.Ordinal)
                .Replace("_", "\\_", StringComparison.Ordinal);

            var pattern = $"%{escaped}%";

            query = query.Where(user =>
                EF.Functions.ILike(
                    user.Email!,
                    pattern,
                    "\\") ||
                EF.Functions.ILike(
                    user.DisplayName,
                    pattern,
                    "\\"));
        }

        var total = await query.CountAsync(cancellationToken);

        // Calcul en long pour éviter un dépassement entier.
        var offset = ((long)page - 1) * pageSize;

        if (offset > int.MaxValue)
        {
            return BadRequest(new
            {
                Message = "Le numéro de page demandé est trop élevé."
            });
        }

        var users = await query
            .OrderBy(user => user.Email)
            .ThenBy(user => user.Id)
            .Skip((int)offset)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = await BuildUserListAsync(
            users,
            cancellationToken);

        return Ok(new
        {
            Items = items,
            Total = total,
            Page = page,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling(
                (double)total / pageSize)
        });
    }

    /// <summary>Recherche un compte par identifiant et retourne ses informations, ses rôles et son état de suspension, ou une réponse 404.</summary>
    /// <param name="id">Paramètre id de type string.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : HttpGet("users/{id}"). Appels observés dans la syntaxe : IsNullOrWhiteSpace, BadRequest, FirstOrDefaultAsync, AsNoTracking, NotFound, GetRolesAsync, Ok, IsSuspended.</remarks>
    [HttpGet("users/{id}")]
    public async Task<IActionResult> GetUser(
        string id,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return BadRequest(new
            {
                Message = UserIdRequiredMessage
            });
        }

        var user = await _users.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.Id == id,
                cancellationToken);

        if (user is null)
        {
            return NotFound(new
            {
                Message = UserNotFoundMessage
            });
        }

        var roles = await _users.GetRolesAsync(user);

        return Ok(new
        {
            user.Id,
            user.Email,
            user.DisplayName,
            user.EmailConfirmed,
            Roles = roles,
            IsSuspended = IsSuspended(user),
            user.LockoutEnd
        });
    }

    /// <summary>Suspend un compte joueur pendant sept jours dans une transaction et renouvelle son SecurityStamp.</summary>
    /// <param name="id">Paramètre id de type string.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpPost("users/{id}/suspend") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : IsNullOrWhiteSpace, BadRequest, BeginTransactionAsync, FindLockedUserAsync, NotFound, IsInRoleAsync, Conflict, IsSuspended, SetLockoutEnabledAsync, AddDays, SetLockoutEndDateAsync, UpdateSecurityStampAsync, CommitAsync, Ok.</remarks>
    [HttpPost("users/{id}/suspend")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SuspendUser(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return BadRequest(new
            {
                Message = UserIdRequiredMessage
            });
        }

        // Verrouiller la ligne avant les contrôles et les modifications Identity.
        // La transaction est annulée automatiquement en cas de retour anticipé.
        await using var transaction = await _db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted);

        var user = await FindLockedUserAsync(id, CancellationToken.None);

        if (user is null)
        {
            return NotFound(new
            {
                Message = UserNotFoundMessage
            });
        }

        if (await _users.IsInRoleAsync(user, AdminRole))
        {
            return Conflict(new
            {
                Message = "Un compte administrateur ne peut pas être suspendu."
            });
        }

        if (!await _users.IsInRoleAsync(user, PlayerRole))
        {
            return Conflict(new
            {
                Message = "La suspension est réservée aux comptes joueurs."
            });
        }

        if (IsSuspended(user))
        {
            return Conflict(new
            {
                Message = "Ce compte est déjà verrouillé."
            });
        }

        // Activer le verrouillage pour les comptes
        // qui ne l'auraient pas encore activé.
        if (!user.LockoutEnabled)
        {
            var enableResult =
                await _users.SetLockoutEnabledAsync(user, true);

            if (!enableResult.Succeeded)
            {
                return Conflict(new
                {
                    Message = "Impossible d'activer la suspension."
                });
            }
        }

        var lockoutEnd =
            DateTimeOffset.UtcNow.AddDays(SuspensionDays);

        var lockResult = await _users.SetLockoutEndDateAsync(
            user,
            lockoutEnd);

        if (!lockResult.Succeeded)
        {
            return Conflict(new
            {
                Message = "La suspension du compte a échoué."
            });
        }

        // Invalider les cookies existants au prochain
        // contrôle du SecurityStamp par Identity.
        var stampResult = await _users.UpdateSecurityStampAsync(user);

        if (!stampResult.Succeeded)
        {
            return Conflict(new
            {
                Message = "Le verrouillage a été enregistré, " +
                          "mais l'invalidation des sessions a échoué."
            });
        }

        await transaction.CommitAsync();

        return Ok(new
        {
            Message = "Compte suspendu pour 7 jours.",
            LockoutEnd = lockoutEnd
        });
    }

    /// <summary>Déverrouille un joueur suspendu et réinitialise son compteur d’échecs.</summary>
    /// <param name="id">Paramètre id de type string.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpPost("users/{id}/reactivate") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : IsNullOrWhiteSpace, BadRequest, BeginTransactionAsync, FindLockedUserAsync, NotFound, IsInRoleAsync, Conflict, IsSuspended, SetLockoutEndDateAsync, ResetAccessFailedCountAsync, CommitAsync, Ok.</remarks>
    [HttpPost("users/{id}/reactivate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReactivateUser(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return BadRequest(new
            {
                Message = UserIdRequiredMessage
            });
        }

        // Verrouiller la ligne avant les contrôles et les modifications Identity.
        // La transaction est annulée automatiquement en cas de retour anticipé.
        await using var transaction = await _db.Database
            .BeginTransactionAsync(IsolationLevel.ReadCommitted);

        var user = await FindLockedUserAsync(id, CancellationToken.None);

        if (user is null)
        {
            return NotFound(new
            {
                Message = UserNotFoundMessage
            });
        }

        if (!await _users.IsInRoleAsync(user, PlayerRole) ||
            await _users.IsInRoleAsync(user, AdminRole))
        {
            return Conflict(new
            {
                Message = "Cette action est réservée aux comptes joueurs."
            });
        }

        if (!IsSuspended(user))
        {
            return Conflict(new
            {
                Message = "Ce compte n'est pas verrouillé."
            });
        }

        var result = await _users.SetLockoutEndDateAsync(
            user,
            null);

        if (!result.Succeeded)
        {
            return Conflict(new
            {
                Message = "La réactivation du compte a échoué."
            });
        }

        var resetResult =
            await _users.ResetAccessFailedCountAsync(user);

        if (!resetResult.Succeeded)
        {
            return Conflict(new
            {
                Message = "Le compte a été déverrouillé, " +
                          "mais le compteur d'échecs n'a pas été réinitialisé."
            });
        }

        await transaction.CommitAsync();

        return Ok(new
        {
            Message = "Le compte joueur a été réactivé."
        });
    }

    /// <summary>Supprime un compte sous transaction après contrôle des droits, du dernier administrateur et des ressources encore possédées.</summary>
    /// <param name="id">Paramètre id de type string.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpDelete("users/{id}") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : IsNullOrWhiteSpace, BadRequest, FindFirstValue, Equals, Conflict, BeginTransactionAsync, ExecuteSqlRawAsync, FindLockedUserAsync, NotFound, IsInRoleAsync, GetUsersInRoleAsync, CanDeleteAdmin, AnyAsync, ToListAsync.</remarks>
    [HttpDelete("users/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(
        string id,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return BadRequest(new
            {
                Message = UserIdRequiredMessage
            });
        }

        var currentAdminId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        if (string.Equals(
            currentAdminId,
            id,
            StringComparison.Ordinal))
        {
            return Conflict(new
            {
                Message = "Vous ne pouvez pas supprimer votre propre compte."
            });
        }

        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        // Verrou partagé par les suppressions administratives.
        await _db.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(53123, 2)",
            cancellationToken);

        // Verrou commun avec suspension et réactivation : éviter une
        // modification simultanée du compte pendant sa suppression.
        var user = await FindLockedUserAsync(id, cancellationToken);

        if (user is null)
        {
            return NotFound(new
            {
                Message = UserNotFoundMessage
            });
        }

        if (await _users.IsInRoleAsync(user, AdminRole))
        {
            var admins = await _users.GetUsersInRoleAsync(AdminRole);

            if (!AdminAccountDeletionPolicy.CanDeleteAdmin(
                admins.Count))
            {
                return Conflict(new
                {
                    Message = "Le dernier administrateur ne peut pas être supprimé."
                });
            }
        }

        var ownsTournament = await _db.Tournaments
            .AnyAsync(
                tournament => tournament.AdminId == id,
                cancellationToken);

        var ownsFriendlyMatch = await _db.FriendlyMatches
            .AnyAsync(
                match => match.CreatorId == id,
                cancellationToken);

        var ownsCommunityEvent = await _db.CommunityEvents
            .AnyAsync(
                eventItem => eventItem.CreatorId == id,
                cancellationToken);

        if (ownsTournament ||
            ownsFriendlyMatch ||
            ownsCommunityEvent)
        {
            return Conflict(new
            {
                Message = "Ce compte possède encore des ressources. " +
                          "Traitez-les avant de supprimer le compte."
            });
        }

        try
        {
            var tournamentRegistrations =
                await _db.TournamentRegistrations
                    .Where(registration =>
                        registration.PlayerId == id)
                    .ToListAsync(cancellationToken);

            var friendlyRegistrations =
                await _db.FriendlyMatchRegistrations
                    .Where(registration =>
                        registration.PlayerId == id)
                    .ToListAsync(cancellationToken);

            var eventRegistrations =
                await _db.CommunityEventRegistrations
                    .Where(registration =>
                        registration.PlayerId == id)
                    .ToListAsync(cancellationToken);

            _db.TournamentRegistrations.RemoveRange(
                tournamentRegistrations);

            _db.FriendlyMatchRegistrations.RemoveRange(
                friendlyRegistrations);

            _db.CommunityEventRegistrations.RemoveRange(
                eventRegistrations);

            await _db.SaveChangesAsync(cancellationToken);

            var result = await _users.DeleteAsync(user);

            if (!result.Succeeded)
            {
                await transaction.RollbackAsync(cancellationToken);

                return Conflict(new
                {
                    Message = "La suppression a été refusée par Identity."
                });
            }

            await transaction.CommitAsync(cancellationToken);

            return NoContent();
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(cancellationToken);

            return Conflict(new
            {
                Message = "La suppression est impossible : " +
                          "des données métier référencent encore ce compte."
            });
        }
    }

    /// <summary>Retourne les comptes du rôle Player avec identifiant, pseudonyme et adresse électronique.</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpGet("players"). Appels observés dans la syntaxe : GetUsersInRoleAsync, Ok, Select.</remarks>
    [HttpGet("players")]
    public async Task<IActionResult> GetPlayers()
    {
        var players = await _users.GetUsersInRoleAsync(PlayerRole);

        return Ok(players.Select(user => new
        {
            user.Id,
            user.DisplayName,
            user.Email
        }));
    }

    /// <summary>Recherche le compte demandé et vérifie son appartenance au rôle Player avant de retourner ses informations.</summary>
    /// <param name="id">Paramètre id de type string.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : HttpGet("players/{id}"). Appels observés dans la syntaxe : IsNullOrWhiteSpace, BadRequest, FindByIdAsync, IsInRoleAsync, NotFound, Ok.</remarks>
    [HttpGet("players/{id}")]
    public async Task<IActionResult> GetPlayer(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return BadRequest(new
            {
                Message = "Identifiant du joueur obligatoire."
            });
        }

        var user = await _users.FindByIdAsync(id);

        if (user is null ||
            !await _users.IsInRoleAsync(user, PlayerRole))
        {
            return NotFound(new
            {
                Message = "Joueur introuvable."
            });
        }

        return Ok(new
        {
            user.Id,
            user.DisplayName,
            user.Email
        });
    }

    // À appeler dans une transaction : le verrou reste actif jusqu'à sa fin.
    /// <summary>Charge et verrouille un compte Identity par SELECT FOR UPDATE.</summary>
    /// <param name="id">Paramètre id de type string.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;AppUser?&gt;.</returns>
    /// <remarks>Appels observés dans la syntaxe : FirstOrDefaultAsync, FromSqlInterpolated.</remarks>
    private Task<AppUser?> FindLockedUserAsync(
        string id,
        CancellationToken cancellationToken)
    {
        return _db.Users
            .FromSqlInterpolated(
                $@"SELECT * FROM ""AspNetUsers"" WHERE ""Id"" = {id} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Vérifie si le verrouillage du compte est activé et encore valide à la date courante UTC.</summary>
    /// <param name="user">Paramètre user de type AppUser.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    private static bool IsSuspended(AppUser user)
    {
        return user.LockoutEnabled &&
               user.LockoutEnd.HasValue &&
               user.LockoutEnd.Value > DateTimeOffset.UtcNow;
    }

    /// <summary>Construit les données de présentation des comptes et récupère leurs rôles par une requête groupée.</summary>
    /// <param name="users">Paramètre users de type List&lt;AppUser&gt;.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;List&lt;object&gt;&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToList, Select, ToListAsync, Join, Where, AsNoTracking, Contains, ToDictionary, GroupBy, ToArray, OfType, GetValueOrDefault, Empty, IsSuspended.</remarks>
    private async Task<List<object>> BuildUserListAsync(
        List<AppUser> users,
        CancellationToken cancellationToken)
    {
        if (users.Count == 0)
        {
            return new List<object>();
        }

        var userIds = users
            .Select(user => user.Id)
            .ToList();

        var roles = await _db.UserRoles
            .AsNoTracking()
            .Where(role => userIds.Contains(role.UserId))
            .Join(
                _db.Roles.AsNoTracking(),
                userRole => userRole.RoleId,
                role => role.Id,
                (userRole, role) => new
                {
                    userRole.UserId,
                    role.Name
                })
            .ToListAsync(cancellationToken);

        var rolesByUser = roles
            .GroupBy(role => role.UserId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .Select(role => role.Name)
                    .OfType<string>()
                    .ToArray());

        return users
            .Select(user => (object)new
            {
                user.Id,
                user.Email,
                user.DisplayName,
                user.EmailConfirmed,
                Roles = rolesByUser.GetValueOrDefault(user.Id)
                    ?? Array.Empty<string>(),
                IsSuspended = IsSuspended(user),
                user.LockoutEnd
            })
            .ToList();
    }
}