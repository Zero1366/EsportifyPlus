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
    private const int DefaultPageSize = 20;
    private const int MaximumPageSize = 50;
    private readonly AppDbContext _db;

    public EvenementsModel(AppDbContext db) => _db = db;

    public List<CommunityEvent> Events { get; private set; } = [];
    public Dictionary<int, int> RegistrationCounts { get; private set; } = [];
    public Dictionary<int, int> SimulatedDonorCounts { get; private set; } = [];
    public HashSet<int> RegisteredEventIds { get; private set; } = [];
    public Dictionary<int, List<CommunityEventActivity>> RecentActivity { get; private set; } = [];

    public string CurrentFilter { get; private set; } = "all";
    public string CurrentTab { get; private set; } = "official";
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
        IsAdmin = User.IsInRole("Admin");
        IsPlayer = User.IsInRole("Player");
        CurrentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        CurrentFilter = filter?.Trim().ToLowerInvariant() switch
        {
            "official" => "official",
            "community" => "community",
            _ => "all"
        };

        // Compatibilité des anciennes URL /Evenements/official et /community.
        CurrentTab = tab?.Trim().ToLowerInvariant() switch
        {
            "official" => "official",
            "community" => "community",
            "finished" => "finished",
            _ => CurrentFilter is "official" or "community"
                ? CurrentFilter
                : "official"
        };

        PageSize = Math.Clamp(pageSize, 1, MaximumPageSize);
        CurrentPage = Math.Max(1, page);
        var now = DateTime.UtcNow;
        IQueryable<CommunityEvent> query = _db.CommunityEvents.AsNoTracking();

        // Un événement masqué reste accessible à son créateur et à l'Admin.
        // Les autres joueurs ne peuvent consulter que les événements visibles.
        var isAdmin = IsAdmin;
        var currentUserId = CurrentUserId;
        query = query.Where(e =>
            e.IsVisible || isAdmin || e.CreatorId == currentUserId);

        query = CurrentTab switch
        {
            "official" => query.Where(e =>
                e.IsOfficial && !e.IsCompleted && e.EndDate > now),
            "community" => query.Where(e =>
                !e.IsOfficial && !e.IsCompleted && e.EndDate > now),
            _ => query.Where(e => e.IsCompleted || e.EndDate <= now)
        };

        TotalCount = await query.CountAsync(cancellationToken);
        var totalPages = Math.Max(1, TotalPages);
        CurrentPage = Math.Min(CurrentPage, totalPages);

        Events = await query
            .OrderBy(e => e.StartDate)
            .ThenBy(e => e.Id)
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);

        if (Events.Count == 0)
        {
            return;
        }

        var eventIds = Events.Select(e => e.Id).ToList();
        RegistrationCounts = await _db.CommunityEventRegistrations
            .Where(e => eventIds.Contains(e.CommunityEventId))
            .GroupBy(e => e.CommunityEventId)
            .Select(g => new { EventId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(e => e.EventId, e => e.Count, cancellationToken);

        SimulatedDonorCounts = await _db.CommunityEventActivities
            .Where(e => eventIds.Contains(e.CommunityEventId) &&
                e.ActivityType == FictionalContribution)
            .GroupBy(e => e.CommunityEventId)
            .Select(g => new { EventId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(e => e.EventId, e => e.Count, cancellationToken);

        // Conserver les cinq activités les plus récentes par événement.
        var recentActivities = await _db.CommunityEvents
            .AsNoTracking()
            .Where(e => eventIds.Contains(e.Id))
            .SelectMany(e => _db.CommunityEventActivities
                .AsNoTracking()
                .Where(a => a.CommunityEventId == e.Id)
                .OrderByDescending(a => a.OccurredAt)
                .ThenByDescending(a => a.SequenceNumber)
                .Take(5))
            .ToListAsync(cancellationToken);

        RecentActivity = recentActivities
            .GroupBy(e => e.CommunityEventId)
            .ToDictionary(g => g.Key, g => g
                .OrderByDescending(e => e.OccurredAt)
                .ThenByDescending(e => e.SequenceNumber)
                .ToList());

        if (IsPlayer && !string.IsNullOrWhiteSpace(CurrentUserId))
        {
            RegisteredEventIds = await _db.CommunityEventRegistrations
                .Where(e => eventIds.Contains(e.CommunityEventId) &&
                    e.PlayerId == CurrentUserId)
                .Select(e => e.CommunityEventId)
                .ToHashSetAsync(cancellationToken);
        }
    }
}