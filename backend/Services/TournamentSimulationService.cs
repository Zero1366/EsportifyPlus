
using System.Data;
using System.Security.Cryptography;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Services;

/// <summary>Gère les participants simulés et les résultats des tournois simulés.</summary>
public sealed class TournamentSimulationService
{
    // Délai historique des simulations classiques.
    /// <summary>Champ LockWindow de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly TimeSpan LockWindow =
        TimeSpan.FromMinutes(5);

    // Durée réelle de la simulation rapide, après préparation.
    /// <summary>Propriété QuickDemoDuration de type TimeSpan.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get.</remarks>
    public static TimeSpan QuickDemoDuration { get; } =
        TimeSpan.FromMinutes(15);

    /// <summary>Champ TeamNames de type string[].</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static readonly string[] TeamNames =
    [
        "Shadow Wolves",
        "Phoenix Rising",
        "Nova Squad",
        "Storm Breakers",
        "Crimson Dragons",
        "Cyber Titans",
        "Frost Guardians",
        "Thunder Hawks"
    ];

    /// <summary>Champ _db de type AppDbContext.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly AppDbContext _db;

    /// <summary>Initialise une instance de TournamentSimulationService avec les dépendances indiquées par la signature.</summary>
    /// <param name="db">Contexte de données AppDbContext.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public TournamentSimulationService(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>Opération : AddSimulatedPlayersAsync (TournamentSimulationService).</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;int&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : BeginTransactionAsync, FindLockedTournamentAsync, CanAddSimulatedPlayers, CountAsync, Min, GetInt32, SaveChangesAsync, CommitAsync.</remarks>
    public async Task<int> AddSimulatedPlayersAsync(
        int tournamentId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var tournament = await FindLockedTournamentAsync(
            tournamentId,
            cancellationToken);

        if (tournament is null)
        {
            return 0;
        }

        var now = DateTime.UtcNow;

        if (!CanAddSimulatedPlayers(tournament, now))
        {
            return 0;
        }

        var realPlayers = await _db.TournamentRegistrations
            .CountAsync(
                registration =>
                    registration.TournamentId == tournamentId,
                cancellationToken);

        var occupiedPlaces =
            (long)realPlayers +
            tournament.SimulatedPlayersCount;

        if (occupiedPlaces >= tournament.MaxPlayers)
        {
            return 0;
        }

        var freePlaces =
            (long)tournament.MaxPlayers - occupiedPlaces;

        var addedPlayers = (int)Math.Min(
            freePlaces,
            RandomNumberGenerator.GetInt32(1, 4));

        tournament.SimulatedPlayersCount += addedPlayers;

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return addedPlayers;
    }

    /// <summary>Opération : CompleteTournamentAsync (TournamentSimulationService).</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : BeginTransactionAsync, FindLockedTournamentAsync, CanCompleteTournament, CountAsync, GenerateMatchResult, SaveChangesAsync, CommitAsync.</remarks>
    public async Task<bool> CompleteTournamentAsync(
        int tournamentId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await _db.Database
            .BeginTransactionAsync(
                IsolationLevel.ReadCommitted,
                cancellationToken);

        var tournament = await FindLockedTournamentAsync(
            tournamentId,
            cancellationToken);

        if (tournament is null)
        {
            return false;
        }

        var now = DateTime.UtcNow;

        if (!CanCompleteTournament(tournament, now))
        {
            return false;
        }

        var realPlayers = await _db.TournamentRegistrations
            .CountAsync(
                registration =>
                    registration.TournamentId == tournamentId,
                cancellationToken);

        if (realPlayers > tournament.MaxPlayers ||
            tournament.SimulatedPlayersCount < 0 ||
            (long)realPlayers +
                tournament.SimulatedPlayersCount >
                tournament.MaxPlayers)
        {
            return false;
        }

        // Compléter les dernières places fictives à l'échéance.
        // Aucune inscription réelle n'est modifiée.
        var availableForSimulation =
            tournament.MaxPlayers - realPlayers;

        tournament.SimulatedPlayersCount =
            availableForSimulation;

        GenerateMatchResult(tournament);

        tournament.IsCompleted = true;
        tournament.CompletedAt = now;

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }

    /// <summary>Recherche : FindLockedTournamentAsync (TournamentSimulationService).</summary>
    /// <param name="tournamentId">Identifiant du tournoi.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat de type Task&lt;Tournament?&gt;.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : FirstOrDefaultAsync, FromSqlInterpolated.</remarks>
    private async Task<Tournament?> FindLockedTournamentAsync(
        int tournamentId,
        CancellationToken cancellationToken)
    {
        return await _db.Tournaments
            .FromSqlInterpolated(
                $"SELECT * FROM \"Tournaments\" WHERE \"Id\" = {tournamentId} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    /// <summary>Contrôle : CanAddSimulatedPlayers (TournamentSimulationService).</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament.</param>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : Add.</remarks>
    private static bool CanAddSimulatedPlayers(
        Tournament tournament,
        DateTime now)
    {
        if (!tournament.IsOfficial ||
            !tournament.IsSimulated ||
            tournament.IsCompleted ||
            tournament.MaxPlayers < 2 ||
            tournament.SimulatedPlayersCount < 0)
        {
            return false;
        }

        if (tournament.IsQuickMode)
        {
            // Une simulation rapide doit posséder
            // une date de lancement valide.
            if (!tournament.QuickStartDate.HasValue)
            {
                return false;
            }

            var quickStart = tournament.QuickStartDate.Value;

            if (quickStart >= tournament.StartDate)
            {
                return false;
            }

            // Aucun participant pendant la préparation.
            // Les participants arrivent uniquement
            // entre le lancement et la fin de simulation.
            return now >= quickStart &&
                   now < tournament.StartDate;
        }

        // Comportement historique des simulations classiques.
        return tournament.StartDate > now.Add(LockWindow);
    }

    /// <summary>Contrôle : CanCompleteTournament (TournamentSimulationService).</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament.</param>
    /// <param name="now">Paramètre now de type DateTime.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private static bool CanCompleteTournament(
        Tournament tournament,
        DateTime now)
    {
        if (!tournament.IsOfficial ||
            !tournament.IsSimulated ||
            tournament.IsCompleted ||
            tournament.MaxPlayers < 2 ||
            tournament.StartDate > now)
        {
            return false;
        }

        if (tournament.IsQuickMode)
        {
            // Refuser une simulation rapide
            // dont les dates sont incohérentes.
            if (!tournament.QuickStartDate.HasValue)
            {
                return false;
            }

            if (tournament.QuickStartDate.Value >=
                tournament.StartDate)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Opération : GenerateMatchResult (TournamentSimulationService).</summary>
    /// <param name="tournament">Paramètre tournament de type Tournament.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : GetInt32.</remarks>
    private static void GenerateMatchResult(
        Tournament tournament)
    {
        var firstTeamIndex =
            RandomNumberGenerator.GetInt32(TeamNames.Length);

        var secondTeamIndex =
            RandomNumberGenerator.GetInt32(
                TeamNames.Length - 1);

        if (secondTeamIndex >= firstTeamIndex)
        {
            secondTeamIndex++;
        }

        tournament.TeamOneName =
            TeamNames[firstTeamIndex];

        tournament.TeamTwoName =
            TeamNames[secondTeamIndex];

        var scoreOne =
            RandomNumberGenerator.GetInt32(1, 16);

        var scoreTwo =
            RandomNumberGenerator.GetInt32(1, 16);

        while (scoreOne == scoreTwo)
        {
            scoreTwo = RandomNumberGenerator.GetInt32(1, 16);
        }

        tournament.TeamOneScore = scoreOne;
        tournament.TeamTwoScore = scoreTwo;

        tournament.MatchDurationMinutes =
            RandomNumberGenerator.GetInt32(20, 91);

        tournament.RoundsPlayed = scoreOne + scoreTwo;

        var winningTeam = scoreOne > scoreTwo
            ? "Alpha"
            : "Omega";

        tournament.MvpPlayerName =
            $"SimPlayer-{winningTeam}-" +
            $"{RandomNumberGenerator.GetInt32(1, 100):D2}";
    }
}
