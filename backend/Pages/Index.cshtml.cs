using System.Security.Claims;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Pages;

/// <summary>Modèle Razor de la page d’accueil.</summary>
/// <remarks>Types de base ou interfaces : PageModel.</remarks>
public sealed class IndexModel : PageModel
{
    /// <summary>Constante CompletedActivity de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string CompletedActivity = "completed";
    /// <summary>Constante PublicArchiveLimit de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 5.</remarks>
    private const int PublicArchiveLimit = 5;

    /// <summary>Champ NormalManagementWindow de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan NormalManagementWindow =
        TimeSpan.FromMinutes(3);

    /// <summary>Champ QuickManagementWindow de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan QuickManagementWindow =
        TimeSpan.FromMinutes(1);

    /// <summary>Champ _db de type AppDbContext.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AppDbContext _db;

    /// <summary>Initialise une instance de IndexModel avec les dépendances indiquées par la signature.</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public IndexModel(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Propriété PlayerDisplayName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string PlayerDisplayName { get; private set; } = "Joueur";

    /// <summary>Propriété DernierTournoiEnCours de type Tournament?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public Tournament? DernierTournoiEnCours { get; private set; }

    /// <summary>Propriété TournoisAVenir de type List&lt;Tournament&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public List<Tournament> TournoisAVenir { get; private set; } = [];

    // Archives publiques récentes, limitées à cinq au total sur l’accueil.
    /// <summary>Propriété TournoisArchives de type List&lt;Tournament&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public List<Tournament> TournoisArchives { get; private set; } = [];

    /// <summary>Propriété TournoisAGerer de type List&lt;Tournament&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public List<Tournament> TournoisAGerer { get; private set; } = [];

    /// <summary>Propriété EvenementsAVenir de type List&lt;CommunityEvent&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public List<CommunityEvent> EvenementsAVenir { get; private set; } = [];

    /// <summary>Propriété EvenementsEnCours de type List&lt;CommunityEvent&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public List<CommunityEvent> EvenementsEnCours { get; private set; } = [];

    /// <summary>Propriété EvenementsArchives de type List&lt;CommunityEvent&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public List<CommunityEvent> EvenementsArchives { get; private set; } = [];

    // Les archives masquées ne sont jamais exposées dans les listes publiques.
    // Le propriétaire et l'Admin peuvent les retrouver dans l'espace de gestion.
    /// <summary>Propriété ArchivesTournoisAGerer de type List&lt;Tournament&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public List<Tournament> ArchivesTournoisAGerer { get; private set; } = [];

    /// <summary>Propriété ArchivesEvenementsAGerer de type List&lt;CommunityEvent&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public List<CommunityEvent> ArchivesEvenementsAGerer { get; private set; } = [];

    /// <summary>Propriété RapportsEvenements de type Dictionary&lt;int, string&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public Dictionary<int, string> RapportsEvenements { get; private set; } = [];

    /// <summary>Propriété HistoriqueEvenements de type Dictionary&lt;int, List&lt;CommunityEventActivity&gt;&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public Dictionary<int, List<CommunityEventActivity>> HistoriqueEvenements
    {
        get;
        private set;
    } = [];

    /// <summary>Opération : OnGetAsync (IndexModel).</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ChargerPseudoAsync, ChargerTournoisAsync, ChargerTournoisAGererAsync, ChargerEvenementsAsync, LimiterArchivesPubliques, ChargerArchivesAGererAsync, ChargerRapportsEtHistoriqueAsync.</remarks>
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

    /// <summary>Opération : ChargerPseudoAsync (IndexModel).</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : IsInRole, FindFirstValue, IsNullOrWhiteSpace, FirstOrDefaultAsync, Select, Where, Trim.</remarks>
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

    /// <summary>Opération : ChargerTournoisAsync (IndexModel).</summary>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : FirstOrDefaultAsync, ThenByDescending, OrderByDescending, Where, AsNoTracking, ToListAsync, ThenBy, OrderBy, Take.</remarks>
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

    /// <summary>Opération : ChargerTournoisAGererAsync (IndexModel).</summary>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : IsInRole, FindFirstValue, IsNullOrWhiteSpace, Add, ToListAsync, ThenBy, OrderBy, Where, AsNoTracking, ToList, CanManage, IsManagementLocked.</remarks>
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

    /// <summary>Opération : ChargerEvenementsAsync (IndexModel).</summary>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToListAsync, ThenBy, OrderBy, Where, AsNoTracking, Take, ThenByDescending, OrderByDescending.</remarks>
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

    /// <summary>Opération : LimiterArchivesPubliques (IndexModel).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToList, Take, ThenByDescending, OrderByDescending, Concat, Select, ToHashSet, Where, Contains.</remarks>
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

    /// <summary>Opération : ChargerArchivesAGererAsync (IndexModel).</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : IsInRole, FindFirstValue, IsNullOrWhiteSpace, ToListAsync, ThenByDescending, OrderByDescending, Where, AsNoTracking.</remarks>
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

    /// <summary>Opération : ChargerRapportsEtHistoriqueAsync (IndexModel).</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToList, Select, ToListAsync, ThenByDescending, OrderByDescending, Where, Contains, ToDictionary, GroupBy, First, ChargerHistoriqueEvenementsAsync.</remarks>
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

    /// <summary>Opération : ChargerHistoriqueEvenementsAsync (IndexModel).</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToList, Select, Where, ToListAsync, SelectMany, AsNoTracking, Contains, Take, ThenByDescending, OrderByDescending, ToDictionary, GroupBy.</remarks>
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