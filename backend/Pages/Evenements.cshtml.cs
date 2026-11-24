using System.Security.Claims;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Pages;

[Authorize(Roles = "Player,Admin")]
public sealed class EvenementsModel : PageModel
{
    private const string FictionalContribution = "fictional_contribution";

    private const string OfficialTab = "official";
    private const string CommunityTab = "community";
    private const string FinishedTab = "finished";
    private const string AllFilter = "all";

    private const int DefaultPageSize = 20;
    private const int MaximumPageSize = 50;
    private const int RecentActivityLimit = 5;

    private readonly AppDbContext _db;

    public EvenementsModel(AppDbContext db) => _db = db;

    public List<CommunityEvent> Events { get; private set; } = [];

    public Dictionary<int, int> RegistrationCounts
    {
        get;
        private set;
    } = [];

    public Dictionary<int, int> SimulatedDonorCounts
    {
        get;
        private set;
    } = [];

    public HashSet<int> RegisteredEventIds
    {
        get;
        private set;
    } = [];

    public Dictionary<int, List<CommunityEventActivity>> RecentActivity
    {
        get;
        private set;
    } = [];

    public string CurrentFilter { get; private set; } = AllFilter;
    public string CurrentTab { get; private set; } = OfficialTab;

    public bool IsAdmin { get; private set; }
    public bool IsPlayer { get; private set; }

    public string? CurrentUserId { get; private set; }

    public int CurrentPage { get; private set; } = 1;
    public int PageSize { get; private set; } = DefaultPageSize;
    public int TotalCount { get; private set; }

    public int TotalPages => TotalCount == 0
        ? 0
        : (int)Math.Ceiling((double)TotalCount / PageSize);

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

    private void InitializeUserContext()
    {
        IsAdmin = User.IsInRole("Admin");
        IsPlayer = User.IsInRole("Player");

        CurrentUserId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);
    }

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