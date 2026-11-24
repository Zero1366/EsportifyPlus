using System.Security.Claims;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Pages;

[Authorize(Roles = "Player,Admin")]
public sealed class TournoisModel : PageModel
{
    private const int DefaultPageSize = 20;
    private const int MaximumPageSize = 50;

    private readonly AppDbContext _db;

    public TournoisModel(AppDbContext db)
    {
        _db = db;
    }

    public List<Tournament> Tournois { get; private set; } = [];
    public List<FriendlyMatch> FriendlyMatches { get; private set; } = [];

    public Dictionary<int, int> RegistrationCounts
    {
        get;
        private set;
    } = [];

    public HashSet<int> RegisteredTournamentIds
    {
        get;
        private set;
    } = [];

    [BindProperty(SupportsGet = true)]
    public int PageSize { get; set; } = DefaultPageSize;

    [BindProperty(SupportsGet = true)]
    public int OfficialPage { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int CommunityPage { get; set; } = 1;

    [BindProperty(SupportsGet = true)]
    public int FriendlyPage { get; set; } = 1;

    public int OfficialTotalCount { get; private set; }
    public int CommunityTotalCount { get; private set; }
    public int FriendlyTotalCount { get; private set; }

    public int OfficialTotalPages =>
        CalculateTotalPages(OfficialTotalCount, PageSize);

    public int CommunityTotalPages =>
        CalculateTotalPages(CommunityTotalCount, PageSize);

    public int FriendlyTotalPages =>
        CalculateTotalPages(FriendlyTotalCount, PageSize);

    public async Task OnGetAsync(
        CancellationToken cancellationToken)
    {
        NormalizePagination();

        var isAdmin = User.IsInRole("Admin");
        var userId = User.FindFirstValue(
            ClaimTypes.NameIdentifier);

        await LoadTournamentsAsync(
            isAdmin,
            userId,
            cancellationToken);

        await LoadFriendlyMatchesAsync(
            cancellationToken);

        await LoadRegistrationDataAsync(
            userId,
            cancellationToken);
    }

    private void NormalizePagination()
    {
        PageSize = PageSize == MaximumPageSize
            ? MaximumPageSize
            : DefaultPageSize;

        OfficialPage = Math.Max(1, OfficialPage);
        CommunityPage = Math.Max(1, CommunityPage);
        FriendlyPage = Math.Max(1, FriendlyPage);
    }

    private async Task LoadTournamentsAsync(
        bool isAdmin,
        string? userId,
        CancellationToken cancellationToken)
    {
        // Les tournois masqués restent accessibles
        // à leur propriétaire et aux administrateurs.
        var accessibleTournaments = _db.Tournaments
            .AsNoTracking()
            .Where(tournament =>
                !tournament.IsCompleted &&
                (tournament.IsVisible ||
                 isAdmin ||
                 (!string.IsNullOrEmpty(userId) &&
                  tournament.AdminId == userId)));

        var officialQuery = accessibleTournaments
            .Where(tournament => tournament.IsOfficial);

        var communityQuery = accessibleTournaments
            .Where(tournament => !tournament.IsOfficial);

        OfficialTotalCount = await officialQuery
            .CountAsync(cancellationToken);

        CommunityTotalCount = await communityQuery
            .CountAsync(cancellationToken);

        OfficialPage = Math.Clamp(
            OfficialPage,
            1,
            OfficialTotalPages);

        CommunityPage = Math.Clamp(
            CommunityPage,
            1,
            CommunityTotalPages);

        var officialTournaments = await LoadTournamentPageAsync(
            officialQuery,
            OfficialPage,
            cancellationToken);

        var communityTournaments = await LoadTournamentPageAsync(
            communityQuery,
            CommunityPage,
            cancellationToken);

        Tournois = officialTournaments
            .Concat(communityTournaments)
            .OrderBy(tournament => tournament.StartDate)
            .ThenBy(tournament => tournament.Id)
            .ToList();
    }

    private async Task<List<Tournament>> LoadTournamentPageAsync(
        IQueryable<Tournament> query,
        int currentPage,
        CancellationToken cancellationToken)
    {
        return await query
            .OrderBy(tournament => tournament.StartDate)
            .ThenBy(tournament => tournament.Id)
            .Skip((currentPage - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);
    }

    private async Task LoadFriendlyMatchesAsync(
        CancellationToken cancellationToken)
    {
        var query = _db.FriendlyMatches
            .AsNoTracking();

        FriendlyTotalCount = await query
            .CountAsync(cancellationToken);

        FriendlyPage = Math.Clamp(
            FriendlyPage,
            1,
            FriendlyTotalPages);

        FriendlyMatches = await query
            .OrderBy(match => match.StartDate)
            .ThenBy(match => match.Id)
            .Skip((FriendlyPage - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync(cancellationToken);
    }

    private async Task LoadRegistrationDataAsync(
        string? userId,
        CancellationToken cancellationToken)
    {
        if (Tournois.Count == 0)
        {
            return;
        }

        var tournamentIds = Tournois
            .Select(tournament => tournament.Id)
            .ToList();

        RegistrationCounts = await _db.TournamentRegistrations
            .Where(registration =>
                tournamentIds.Contains(registration.TournamentId))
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

        if (!User.IsInRole("Player") ||
            string.IsNullOrWhiteSpace(userId))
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

    private static int CalculateTotalPages(
        int totalCount,
        int pageSize)
    {
        return Math.Max(
            1,
            (int)Math.Ceiling(totalCount / (double)pageSize));
    }
}