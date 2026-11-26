using System.Security.Claims;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Pages;

/// <summary>Modèle Razor de consultation des événements communautaires.</summary>
/// <remarks>Attributs déclarés : Authorize(Roles = "Player,Admin"). Types de base ou interfaces : PageModel.</remarks>
[Authorize(Roles = "Player,Admin")]
public sealed class EvenementsModel : PageModel
{
    /// <summary>Constante FictionalContribution de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string FictionalContribution = "fictional_contribution";

    /// <summary>Constante OfficialTab de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string OfficialTab = "official";
    /// <summary>Constante CommunityTab de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string CommunityTab = "community";
    /// <summary>Constante FinishedTab de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string FinishedTab = "finished";
    /// <summary>Constante AllFilter de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string AllFilter = "all";

    /// <summary>Constante DefaultPageSize de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 20.</remarks>
    private const int DefaultPageSize = 20;
    /// <summary>Constante MaximumPageSize de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 50.</remarks>
    private const int MaximumPageSize = 50;
    /// <summary>Constante RecentActivityLimit de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 5.</remarks>
    private const int RecentActivityLimit = 5;

    /// <summary>Champ _db de type AppDbContext.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AppDbContext _db;

    /// <summary>Initialise une instance de EvenementsModel avec les dépendances indiquées par la signature.</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public EvenementsModel(AppDbContext db) => _db = db;

    /// <summary>Propriété Events de type List&lt;CommunityEvent&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public List<CommunityEvent> Events { get; private set; } = [];

    /// <summary>Propriété RegistrationCounts de type Dictionary&lt;int, int&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public Dictionary<int, int> RegistrationCounts
    {
        get;
        private set;
    } = [];

    /// <summary>Propriété SimulatedDonorCounts de type Dictionary&lt;int, int&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public Dictionary<int, int> SimulatedDonorCounts
    {
        get;
        private set;
    } = [];

    /// <summary>Propriété RegisteredEventIds de type HashSet&lt;int&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public HashSet<int> RegisteredEventIds
    {
        get;
        private set;
    } = [];

    /// <summary>Propriété RecentActivity de type Dictionary&lt;int, List&lt;CommunityEventActivity&gt;&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public Dictionary<int, List<CommunityEventActivity>> RecentActivity
    {
        get;
        private set;
    } = [];

    /// <summary>Propriété CurrentFilter de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string CurrentFilter { get; private set; } = AllFilter;
    /// <summary>Propriété CurrentTab de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string CurrentTab { get; private set; } = OfficialTab;

    /// <summary>Propriété IsAdmin de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsAdmin { get; private set; }
    /// <summary>Propriété IsPlayer de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsPlayer { get; private set; }

    /// <summary>Propriété CurrentUserId de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string? CurrentUserId { get; private set; }

    /// <summary>Propriété CurrentPage de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int CurrentPage { get; private set; } = 1;
    /// <summary>Propriété PageSize de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int PageSize { get; private set; } = DefaultPageSize;
    /// <summary>Propriété TotalCount de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int TotalCount { get; private set; }

    /// <summary>Propriété TotalPages de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public int TotalPages => TotalCount == 0
        ? 0
        : (int)Math.Ceiling((double)TotalCount / PageSize);

    /// <summary>Opération : OnGetAsync (EvenementsModel).</summary>
    /// <param name="filter">Paramètre filter de type string?.</param>
    /// <param name="tab">Paramètre tab de type string?.</param>
    /// <param name="page">Paramètre page de type int.</param>
    /// <param name="pageSize">Paramètre pageSize de type int.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : InitializeUserContext, NormalizeNavigation, LoadEventsAsync, ToList, Select, LoadRegistrationCountsAsync, LoadSimulatedDonorCountsAsync, LoadRecentActivityAsync, LoadRegisteredEventIdsAsync.</remarks>
    public async Task OnGetAsync(
        string? filter,
        string? tab,
        int page = 1,
        int pageSize = DefaultPageSize,
        CancellationToken cancellationToken = default)
    {
        Response.Headers.CacheControl = "no-store";

        InitializeUserContext();

        NormalizeNavigation(
            filter,
            tab,
            page,
            pageSize);

        await LoadEventsAsync(cancellationToken);

        if (Events.Count == 0)
        {
            return;
        }

        var eventIds = Events
            .Select(e => e.Id)
            .ToList();

        await LoadRegistrationCountsAsync(
            eventIds,
            cancellationToken);

        await LoadSimulatedDonorCountsAsync(
            eventIds,
            cancellationToken);

        await LoadRecentActivityAsync(
            eventIds,
            cancellationToken);

        await LoadRegisteredEventIdsAsync(
            eventIds,
            cancellationToken);
    }

    /// <summary>Opération : InitializeUserContext (EvenementsModel).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : IsInRole, FindFirstValue.</remarks>
    private void InitializeUserContext()
    {
        IsAdmin = User.IsInRole("Admin");
        IsPlayer = User.IsInRole("Player");

        CurrentUserId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);
    }

    /// <summary>Opération : NormalizeNavigation (EvenementsModel).</summary>
    /// <param name="filter">Paramètre filter de type string?.</param>
    /// <param name="tab">Paramètre tab de type string?.</param>
    /// <param name="page">Paramètre page de type int.</param>
    /// <param name="pageSize">Paramètre pageSize de type int.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToLowerInvariant, Clamp, Max.</remarks>
    private void NormalizeNavigation(
        string? filter,
        string? tab,
        int page,
        int pageSize)
    {
        CurrentFilter = filter?.Trim().ToLowerInvariant() switch
        {
            OfficialTab => OfficialTab,
            CommunityTab => CommunityTab,
            _ => AllFilter
        };

        CurrentTab = tab?.Trim().ToLowerInvariant() switch
        {
            OfficialTab => OfficialTab,
            CommunityTab => CommunityTab,
            FinishedTab => FinishedTab,
            _ => CurrentFilter is OfficialTab or CommunityTab
                ? CurrentFilter
                : OfficialTab
        };

        PageSize = Math.Clamp(
            pageSize,
            1,
            MaximumPageSize);

        CurrentPage = Math.Max(1, page);
    }

    /// <summary>Opération : BuildAccessibleEventsQuery (EvenementsModel).</summary>
    /// <returns>Résultat de type IQueryable&lt;CommunityEvent&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Where, AsNoTracking, IsNullOrEmpty.</remarks>
    private IQueryable<CommunityEvent> BuildAccessibleEventsQuery()
    {
        var isAdmin = IsAdmin;
        var currentUserId = CurrentUserId;

        // Les événements masqués restent accessibles
        // à leur créateur et aux administrateurs.
        return _db.CommunityEvents
            .AsNoTracking()
            .Where(e =>
                e.IsVisible ||
                isAdmin ||
                (!string.IsNullOrEmpty(currentUserId) &&
                 e.CreatorId == currentUserId));
    }

    /// <summary>Opération : ApplyTabFilter (EvenementsModel).</summary>
    /// <param name="query">Paramètre query de type IQueryable&lt;CommunityEvent&gt;.</param>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <returns>Résultat de type IQueryable&lt;CommunityEvent&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Where.</remarks>
    private IQueryable<CommunityEvent> ApplyTabFilter(
        IQueryable<CommunityEvent> query,
        DateTime now)
    {
        return CurrentTab switch
        {
            OfficialTab => query.Where(e =>
                e.IsOfficial &&
                !e.IsCompleted &&
                e.EndDate > now),

            CommunityTab => query.Where(e =>
                !e.IsOfficial &&
                !e.IsCompleted &&
                e.EndDate > now),

            _ => query.Where(e =>
                e.IsCompleted ||
                e.EndDate <= now)
        };
    }

    /// <summary>Opération : LoadEventsAsync (EvenementsModel).</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ApplyTabFilter, BuildAccessibleEventsQuery, CountAsync, Max, Min, ToListAsync, Take, Skip, ThenBy, OrderBy.</remarks>
    private async Task LoadEventsAsync(
        CancellationToken cancellationToken)
    {
        var query = ApplyTabFilter(
            BuildAccessibleEventsQuery(),
            DateTime.UtcNow);

        TotalCount = await query.CountAsync(
            cancellationToken);

        var totalPages = Math.Max(1, TotalPages);

        CurrentPage = Math.Min(
            CurrentPage,
            totalPages);

        if (TotalCount == 0)
        {
            return;
        }

        Events = await query
            .OrderBy(e => e.StartDate)
            .ThenBy(e => e.Id)
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);
    }

    /// <summary>Opération : LoadRegistrationCountsAsync (EvenementsModel).</summary>
    /// <param name="eventIds">Paramètre eventIds de type List&lt;int&gt;.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToDictionaryAsync, Select, GroupBy, Where, Contains, Count.</remarks>
    private async Task LoadRegistrationCountsAsync(
        List<int> eventIds,
        CancellationToken cancellationToken)
    {
        RegistrationCounts = await _db.CommunityEventRegistrations
            .Where(e =>
                eventIds.Contains(e.CommunityEventId))
            .GroupBy(e => e.CommunityEventId)
            .Select(g => new
            {
                EventId = g.Key,
                Count = g.Count()
            })
            .ToDictionaryAsync(
                e => e.EventId,
                e => e.Count,
                cancellationToken);
    }

    /// <summary>Opération : LoadSimulatedDonorCountsAsync (EvenementsModel).</summary>
    /// <param name="eventIds">Paramètre eventIds de type List&lt;int&gt;.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToDictionaryAsync, Select, GroupBy, Where, Contains, Count.</remarks>
    private async Task LoadSimulatedDonorCountsAsync(
        List<int> eventIds,
        CancellationToken cancellationToken)
    {
        SimulatedDonorCounts = await _db.CommunityEventActivities
            .Where(e =>
                eventIds.Contains(e.CommunityEventId) &&
                e.ActivityType == FictionalContribution)
            .GroupBy(e => e.CommunityEventId)
            .Select(g => new
            {
                EventId = g.Key,
                Count = g.Count()
            })
            .ToDictionaryAsync(
                e => e.EventId,
                e => e.Count,
                cancellationToken);
    }

    /// <summary>Opération : LoadRecentActivityAsync (EvenementsModel).</summary>
    /// <param name="eventIds">Paramètre eventIds de type List&lt;int&gt;.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToListAsync, SelectMany, Where, AsNoTracking, Contains, Take, ThenByDescending, OrderByDescending, ToDictionary, GroupBy, ToList.</remarks>
    private async Task LoadRecentActivityAsync(
        List<int> eventIds,
        CancellationToken cancellationToken)
    {
        // Limiter le chargement aux activités récentes
        // des événements présents sur la page.
        var recentActivities = await _db.CommunityEvents
            .AsNoTracking()
            .Where(e => eventIds.Contains(e.Id))
            .SelectMany(e => _db.CommunityEventActivities
                .AsNoTracking()
                .Where(a => a.CommunityEventId == e.Id)
                .OrderByDescending(a => a.OccurredAt)
                .ThenByDescending(a => a.SequenceNumber)
                .Take(RecentActivityLimit))
            .ToListAsync(cancellationToken);

        RecentActivity = recentActivities
            .GroupBy(e => e.CommunityEventId)
            .ToDictionary(
                g => g.Key,
                g => g
                    .OrderByDescending(e => e.OccurredAt)
                    .ThenByDescending(e => e.SequenceNumber)
                    .ToList());
    }

    /// <summary>Opération : LoadRegisteredEventIdsAsync (EvenementsModel).</summary>
    /// <param name="eventIds">Paramètre eventIds de type List&lt;int&gt;.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : IsNullOrWhiteSpace, ToHashSetAsync, Select, Where, Contains.</remarks>
    private async Task LoadRegisteredEventIdsAsync(
        List<int> eventIds,
        CancellationToken cancellationToken)
    {
        if (!IsPlayer ||
            string.IsNullOrWhiteSpace(CurrentUserId))
        {
            return;
        }

        RegisteredEventIds = await _db.CommunityEventRegistrations
            .Where(e =>
                eventIds.Contains(e.CommunityEventId) &&
                e.PlayerId == CurrentUserId)
            .Select(e => e.CommunityEventId)
            .ToHashSetAsync(cancellationToken);
    }
}