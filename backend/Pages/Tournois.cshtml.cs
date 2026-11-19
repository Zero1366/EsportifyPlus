using System.Security.Claims;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Pages;

[Authorize(Roles = "Player,Admin")]
public sealed class TournoisModel : PageModel
{
    private readonly AppDbContext _db;

    public TournoisModel(AppDbContext db)
    {
        _db = db;
    }

    public List<Tournament> Tournois { get; private set; } = [];
    public List<FriendlyMatch> FriendlyMatches { get; private set; } = [];
    public Dictionary<int, int> RegistrationCounts { get; private set; } = [];
    public HashSet<int> RegisteredTournamentIds { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        var isAdmin = User.IsInRole("Admin");
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Les tournois masqués restent accessibles à leur propriétaire
        // et aux administrateurs, mais pas aux autres joueurs.
        Tournois = await _db.Tournaments
            .AsNoTracking()
            .Where(tournament =>
                !tournament.IsCompleted &&
                (tournament.IsVisible ||
                 isAdmin ||
                 (!string.IsNullOrEmpty(userId) && tournament.AdminId == userId)))
            .OrderBy(tournament => tournament.StartDate)
            .ThenBy(tournament => tournament.Id)
            .ToListAsync(cancellationToken);

        FriendlyMatches = await _db.FriendlyMatches
            .AsNoTracking()
            .OrderBy(match => match.StartDate)
            .ThenBy(match => match.Id)
            .ToListAsync(cancellationToken);

        if (Tournois.Count == 0)
        {
            return;
        }

        var tournamentIds = Tournois
            .Select(tournament => tournament.Id)
            .ToList();

        RegistrationCounts = await _db.TournamentRegistrations
            .Where(registration => tournamentIds.Contains(registration.TournamentId))
            .GroupBy(registration => registration.TournamentId)
            .Select(group => new
            {
                TournamentId = group.Key,
                Count = group.Count()
            })
            .ToDictionaryAsync(
                item => item.TournamentId,
                item => item.Count,
                cancellationToken);

        if (!User.IsInRole("Player") || string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        RegisteredTournamentIds = await _db.TournamentRegistrations
            .Where(registration =>
                registration.PlayerId == userId &&
                tournamentIds.Contains(registration.TournamentId))
            .Select(registration => registration.TournamentId)
            .ToHashSetAsync(cancellationToken);
    }
}