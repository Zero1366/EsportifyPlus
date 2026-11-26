using System.Security.Claims;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Pages;

/// <summary>Modèle Razor de consultation et gestion des compétitions.</summary>
/// <remarks>Attributs déclarés : Authorize(Roles = "Player,Admin"). Types de base ou interfaces : PageModel.</remarks>
[Authorize(Roles = "Player,Admin")]
public sealed class TournoisModel : PageModel
{
    /// <summary>Constante DefaultPageSize de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 20.</remarks>
    private const int DefaultPageSize = 20;
    /// <summary>Constante MaximumPageSize de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 50.</remarks>
    private const int MaximumPageSize = 50;

    /// <summary>Champ _db de type AppDbContext.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AppDbContext _db;

    /// <summary>Initialise une instance de TournoisModel avec les dépendances indiquées par la signature.</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public TournoisModel(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Propriété Tournois de type List&lt;Tournament&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public List<Tournament> Tournois { get; private set; } = [];
    /// <summary>Propriété FriendlyMatches de type List&lt;FriendlyMatch&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public List<FriendlyMatch> FriendlyMatches { get; private set; } = [];

    /// <summary>Propriété RegistrationCounts de type Dictionary&lt;int, int&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public Dictionary<int, int> RegistrationCounts
    {
        get;
        private set;
    } = [];

    /// <summary>Propriété RegisteredTournamentIds de type HashSet&lt;int&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public HashSet<int> RegisteredTournamentIds
    {
        get;
        private set;
    } = [];

    /// <summary>Propriété PageSize de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : BindProperty. Accesseurs déclarés : get, set.</remarks>
    [BindProperty(SupportsGet = true)]
    public int PageSize { get; set; } = DefaultPageSize;

    /// <summary>Propriété OfficialPage de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : BindProperty. Accesseurs déclarés : get, set.</remarks>
    [BindProperty(SupportsGet = true)]
    public int OfficialPage { get; set; } = 1;

    /// <summary>Propriété CommunityPage de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : BindProperty. Accesseurs déclarés : get, set.</remarks>
    [BindProperty(SupportsGet = true)]
    public int CommunityPage { get; set; } = 1;

    /// <summary>Propriété FriendlyPage de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : BindProperty. Accesseurs déclarés : get, set.</remarks>
    [BindProperty(SupportsGet = true)]
    public int FriendlyPage { get; set; } = 1;

    /// <summary>Propriété OfficialTotalCount de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int OfficialTotalCount { get; private set; }
    /// <summary>Propriété CommunityTotalCount de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int CommunityTotalCount { get; private set; }
    /// <summary>Propriété FriendlyTotalCount de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int FriendlyTotalCount { get; private set; }

    /// <summary>Propriété OfficialTotalPages de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public int OfficialTotalPages =>
        CalculateTotalPages(OfficialTotalCount, PageSize);

    /// <summary>Propriété CommunityTotalPages de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public int CommunityTotalPages =>
        CalculateTotalPages(CommunityTotalCount, PageSize);

    /// <summary>Propriété FriendlyTotalPages de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public int FriendlyTotalPages =>
        CalculateTotalPages(FriendlyTotalCount, PageSize);

    /// <summary>Opération : OnGetAsync (TournoisModel).</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : NormalizePagination, IsInRole, FindFirstValue, LoadTournamentsAsync, LoadFriendlyMatchesAsync, LoadRegistrationDataAsync.</remarks>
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

    /// <summary>Opération : NormalizePagination (TournoisModel).</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Max.</remarks>
    private void NormalizePagination()
    {
        PageSize = PageSize == MaximumPageSize
            ? MaximumPageSize
            : DefaultPageSize;

        OfficialPage = Math.Max(1, OfficialPage);
        CommunityPage = Math.Max(1, CommunityPage);
        FriendlyPage = Math.Max(1, FriendlyPage);
    }

    /// <summary>Opération : LoadTournamentsAsync (TournoisModel).</summary>
    /// <param name="isAdmin">Paramètre isAdmin de type bool.</param>
    /// <param name="userId">Identifiant du compte utilisateur.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Where, AsNoTracking, IsNullOrEmpty, CountAsync, Clamp, LoadTournamentPageAsync, ToList, ThenBy, OrderBy, Concat.</remarks>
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

    /// <summary>Opération : LoadTournamentPageAsync (TournoisModel).</summary>
    /// <param name="query">Paramètre query de type IQueryable&lt;Tournament&gt;.</param>
    /// <param name="currentPage">Paramètre currentPage de type int.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;List&lt;Tournament&gt;&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToListAsync, Take, Skip, ThenBy, OrderBy.</remarks>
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

    /// <summary>Opération : LoadFriendlyMatchesAsync (TournoisModel).</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : AsNoTracking, CountAsync, Clamp, ToListAsync, Take, Skip, ThenBy, OrderBy.</remarks>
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

    /// <summary>Opération : LoadRegistrationDataAsync (TournoisModel).</summary>
    /// <param name="userId">Identifiant du compte utilisateur.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ToList, Select, ToDictionaryAsync, GroupBy, Where, Contains, Count, IsInRole, IsNullOrWhiteSpace, ToHashSetAsync.</remarks>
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

    /// <summary>Opération : CalculateTotalPages (TournoisModel).</summary>
    /// <param name="totalCount">Paramètre totalCount de type int.</param>
    /// <param name="pageSize">Paramètre pageSize de type int.</param>
    /// <returns>Résultat de type int.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Max, Ceiling.</remarks>
    private static int CalculateTotalPages(
        int totalCount,
        int pageSize)
    {
        return Math.Max(
            1,
            (int)Math.Ceiling(totalCount / (double)pageSize));
    }
}