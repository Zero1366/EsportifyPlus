using System.Security.Claims;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Pages;

public sealed class IndexModel : PageModel
{
    private const string CompletedActivity = "completed";
    private const int PublicArchiveLimit = 5;

    private static readonly TimeSpan NormalManagementWindow =
        TimeSpan.FromMinutes(3);

    private static readonly TimeSpan QuickManagementWindow =
        TimeSpan.FromMinutes(1);

    private readonly AppDbContext _db;

    public IndexModel(AppDbContext db)
    {
        _db = db;
    }

    public string PlayerDisplayName { get; private set; } = "Joueur";

    public Tournament? DernierTournoiEnCours { get; private set; }

    public List<Tournament> TournoisAVenir { get; private set; } = [];

    // Archives publiques récentes, limitées à cinq au total sur l’accueil.
    public List<Tournament> TournoisArchives { get; private set; } = [];

    public List<Tournament> TournoisAGerer { get; private set; } = [];

    public List<CommunityEvent> EvenementsAVenir { get; private set; } = [];

    public List<CommunityEvent> EvenementsEnCours { get; private set; } = [];

    public List<CommunityEvent> EvenementsArchives { get; private set; } = [];

    // Les archives masquées ne sont jamais exposées dans les listes publiques.
    // Le propriétaire et l'Admin peuvent les retrouver dans l'espace de gestion.
    public List<Tournament> ArchivesTournoisAGerer { get; private set; } = [];

    public List<CommunityEvent> ArchivesEvenementsAGerer { get; private set; } = [];

    public Dictionary<int, string> RapportsEvenements { get; private set; } = [];

    public Dictionary<int, List<CommunityEventActivity>> HistoriqueEvenements
    {
        get;
        private set;
    } = [];

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        await ChargerPseudoAsync(cancellationToken);

        var now = DateTime.UtcNow;

        await ChargerTournoisAsync(now, cancellationToken);
        await ChargerTournoisAGererAsync(now, cancellationToken);
        await ChargerEvenementsAsync(now, cancellationToken);
        LimiterArchivesPubliques();
        await ChargerArchivesAGererAsync(cancellationToken);
        await ChargerRapportsEtHistoriqueAsync(cancellationToken);
    }

    private async Task ChargerPseudoAsync(
        CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated != true ||
            User.IsInRole("Admin"))
        {
            return;
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        var displayName = await _db.Users
            .Where(user => user.Id == userId)
            .Select(user => user.DisplayName)
            .FirstOrDefaultAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(displayName))
        {
            PlayerDisplayName = displayName.Trim();
        }
    }

    private async Task ChargerTournoisAsync(
        DateTime now,
        CancellationToken cancellationToken)
    {
        DernierTournoiEnCours = await _db.Tournaments
            .AsNoTracking()
            .Where(t =>
                t.IsVisible &&
                !t.IsCompleted &&
                !t.IsSimulated &&
                t.StartDate <= now)
            .OrderByDescending(t => t.StartDate)
            .ThenByDescending(t => t.Id)
            .FirstOrDefaultAsync(cancellationToken);

        TournoisAVenir = await _db.Tournaments
            .AsNoTracking()
            .Where(t =>
                t.IsVisible &&
                !t.IsCompleted &&
                t.StartDate > now)
            .OrderBy(t => t.StartDate)
            .ThenBy(t => t.Id)
            .ToListAsync(cancellationToken);

        TournoisArchives = await _db.Tournaments
            .AsNoTracking()
            .Where(t =>
                t.IsVisible &&
                t.IsCompleted &&
                t.CompletedAt != null)
            .OrderByDescending(t => t.CompletedAt)
            .ThenByDescending(t => t.Id)
            .Take(PublicArchiveLimit)
            .ToListAsync(cancellationToken);
    }

    private async Task ChargerTournoisAGererAsync(
        DateTime now,
        CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated != true)
        {
            return;
        }

        var isAdmin = User.IsInRole("Admin");
        var isPlayer = User.IsInRole("Player");

        if (!isAdmin && !isPlayer)
        {
            return;
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        var normalDeadline = now.Add(NormalManagementWindow);
        var quickDeadline = now.Add(QuickManagementWindow);

        // Panneau historique de modification : mêmes droits et délais.
        // Les tournois masqués appartenant à l'utilisateur y restent présents.
        var tournois = await _db.Tournaments
            .AsNoTracking()
            .Where(t =>
                !t.IsCompleted &&
                t.AdminId == userId &&
                (isAdmin
                    ? t.IsOfficial
                    : !t.IsOfficial) &&
                (
                    (!t.IsQuickMode &&
                     t.StartDate > normalDeadline)
                    ||
                    (t.IsQuickMode &&
                     t.IsOfficial &&
                     t.IsSimulated &&
                     t.QuickStartDate.HasValue &&
                     t.QuickStartDate.Value > quickDeadline &&
                     t.StartDate > now)
                ))
            .OrderBy(t => t.IsQuickMode
                ? t.QuickStartDate
                : t.StartDate)
            .ThenBy(t => t.Id)
            .ToListAsync(cancellationToken);

        TournoisAGerer = tournois
            .Where(t =>
                TournamentLifecyclePolicy.CanManage(
                    t,
                    userId,
                    isAdmin) &&
                !TournamentLifecyclePolicy.IsManagementLocked(
                    t,
                    now))
            .ToList();
    }

    private async Task ChargerEvenementsAsync(
        DateTime now,
        CancellationToken cancellationToken)
    {
        EvenementsAVenir = await _db.CommunityEvents
            .AsNoTracking()
            .Where(e =>
                e.IsVisible &&
                !e.IsCompleted &&
                e.StartDate > now)
            .OrderBy(e => e.StartDate)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

        EvenementsEnCours = await _db.CommunityEvents
            .AsNoTracking()
            .Where(e =>
                e.IsVisible &&
                !e.IsCompleted &&
                e.StartDate <= now &&
                e.EndDate > now)
            .OrderBy(e => e.EndDate)
            .ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

        EvenementsArchives = await _db.CommunityEvents
            .AsNoTracking()
            .Where(e =>
                e.IsVisible &&
                e.IsCompleted &&
                e.CompletedAt != null)
            .OrderByDescending(e => e.CompletedAt)
            .ThenByDescending(e => e.Id)
            .Take(PublicArchiveLimit)
            .ToListAsync(cancellationToken);
    }

    private void LimiterArchivesPubliques()
    {
        // Les deux requêtes ont déjà retenu les cinq archives les plus récentes
        // de chaque type. On retient ensuite les cinq plus récentes au total.
        var selections = TournoisArchives
            .Select(t => (Type: "t", Id: t.Id, Date: t.CompletedAt!.Value))
            .Concat(EvenementsArchives.Select(e =>
                (Type: "e", Id: e.Id, Date: e.CompletedAt!.Value)))
            .OrderByDescending(item => item.Date)
            .ThenByDescending(item => item.Id)
            .Take(PublicArchiveLimit)
            .ToList();

        var tournamentIds = selections
            .Where(item => item.Type == "t")
            .Select(item => item.Id)
            .ToHashSet();
        var eventIds = selections
            .Where(item => item.Type == "e")
            .Select(item => item.Id)
            .ToHashSet();

        TournoisArchives = TournoisArchives
            .Where(t => tournamentIds.Contains(t.Id)).ToList();
        EvenementsArchives = EvenementsArchives
            .Where(e => eventIds.Contains(e.Id)).ToList();
    }

    private async Task ChargerArchivesAGererAsync(
        CancellationToken cancellationToken)
    {
        if (User.Identity?.IsAuthenticated != true ||
            (!User.IsInRole("Admin") && !User.IsInRole("Player")))
        {
            return;
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        var isAdmin = User.IsInRole("Admin");

        ArchivesTournoisAGerer = await _db.Tournaments
            .AsNoTracking()
            .Where(t =>
                t.IsCompleted &&
                t.CompletedAt != null &&
                (isAdmin || t.AdminId == userId))
            .OrderByDescending(t => t.CompletedAt)
            .ThenByDescending(t => t.Id)
            .ToListAsync(cancellationToken);

        ArchivesEvenementsAGerer = await _db.CommunityEvents
            .AsNoTracking()
            .Where(e =>
                e.IsCompleted &&
                e.CompletedAt != null &&
                (isAdmin || e.CreatorId == userId))
            .OrderByDescending(e => e.CompletedAt)
            .ThenByDescending(e => e.Id)
            .ToListAsync(cancellationToken);
    }

    private async Task ChargerRapportsEtHistoriqueAsync(
        CancellationToken cancellationToken)
    {
        if (EvenementsArchives.Count == 0)
        {
            return;
        }

        var archivedEventIds = EvenementsArchives
            .Select(e => e.Id)
            .ToList();

        var completedActivities = await _db.CommunityEventActivities
            .Where(a =>
                archivedEventIds.Contains(a.CommunityEventId) &&
                a.ActivityType == CompletedActivity)
            .OrderByDescending(a => a.OccurredAt)
            .ThenByDescending(a => a.SequenceNumber)
            .ThenByDescending(a => a.Id)
            .Select(a => new
            {
                a.CommunityEventId,
                a.Description
            })
            .ToListAsync(cancellationToken);

        RapportsEvenements = completedActivities
            .GroupBy(a => a.CommunityEventId)
            .ToDictionary(
                group => group.Key,
                group => group.First().Description);

        await ChargerHistoriqueEvenementsAsync(cancellationToken);
    }

    private async Task ChargerHistoriqueEvenementsAsync(
        CancellationToken cancellationToken)
    {
        var simulatedArchiveIds = EvenementsArchives
            .Where(e => e.IsSimulated)
            .Select(e => e.Id)
            .ToList();

        if (simulatedArchiveIds.Count == 0)
        {
            return;
        }

        var activities = await _db.CommunityEvents
            .AsNoTracking()
            .Where(e => simulatedArchiveIds.Contains(e.Id))
            .SelectMany(e => _db.CommunityEventActivities
                .AsNoTracking()
                .Where(a =>
                    a.CommunityEventId == e.Id &&
                    a.ActivityType != CompletedActivity)
                .OrderByDescending(a => a.OccurredAt)
                .ThenByDescending(a => a.SequenceNumber)
                .ThenByDescending(a => a.Id)
                .Take(100))
            .ToListAsync(cancellationToken);

        HistoriqueEvenements = activities
            .GroupBy(a => a.CommunityEventId)
            .ToDictionary(
                group => group.Key,
                group => group
                    .OrderByDescending(a => a.OccurredAt)
                    .ThenByDescending(a => a.SequenceNumber)
                    .ThenByDescending(a => a.Id)
                    .ToList());
    }
}