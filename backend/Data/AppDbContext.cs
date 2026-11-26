using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Esportify.Api.Data;

/// <summary>Contexte Entity Framework Core pour Identity et les entités métier stockées dans PostgreSQL.</summary>
/// <remarks>Types de base ou interfaces : IdentityDbContext&lt;AppUser&gt;.</remarks>
public class AppDbContext : IdentityDbContext<AppUser>
{
    /// <summary>Initialise une instance de AppDbContext avec les dépendances indiquées par la signature.</summary>
    /// <param name="options">Paramètre options de type DbContextOptions&lt;AppDbContext&gt;.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    /// <summary>Propriété Tournaments de type DbSet&lt;Tournament&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public DbSet<Tournament> Tournaments
        => Set<Tournament>();

    /// <summary>Propriété FriendlyMatches de type DbSet&lt;FriendlyMatch&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public DbSet<FriendlyMatch> FriendlyMatches
        => Set<FriendlyMatch>();

    /// <summary>Propriété TournamentRegistrations de type DbSet&lt;TournamentRegistration&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public DbSet<TournamentRegistration> TournamentRegistrations
        => Set<TournamentRegistration>();

    /// <summary>Propriété FriendlyMatchRegistrations de type DbSet&lt;FriendlyMatchRegistration&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public DbSet<FriendlyMatchRegistration> FriendlyMatchRegistrations
        => Set<FriendlyMatchRegistration>();

    /// <summary>Propriété CommunityEvents de type DbSet&lt;CommunityEvent&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public DbSet<CommunityEvent> CommunityEvents
        => Set<CommunityEvent>();

    /// <summary>Propriété CommunityEventRegistrations de type DbSet&lt;CommunityEventRegistration&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public DbSet<CommunityEventRegistration> CommunityEventRegistrations
        => Set<CommunityEventRegistration>();

    /// <summary>Propriété CommunityEventActivities de type DbSet&lt;CommunityEventActivity&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public DbSet<CommunityEventActivity> CommunityEventActivities
        => Set<CommunityEventActivity>();

    /// <summary>Configure le modèle relationnel EF Core, notamment les relations, index et contraintes métier.</summary>
    /// <param name="builder">Paramètre builder de type ModelBuilder.</param>
    /// <remarks>Appels observés dans la syntaxe : OnModelCreating, OnDelete, IsRequired, HasForeignKey, WithMany, HasOne, Entity, HasDefaultValue, Property, HasColumnType, ToTable, HasCheckConstraint, IsUnique, HasIndex.</remarks>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Tournament>()
            .HasOne(t => t.Admin)
            .WithMany()
            .HasForeignKey(t => t.AdminId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Tournament>()
            .Property(t => t.IsOfficial)
            .HasDefaultValue(true);

        // Conserver visibles les tournois existants après migration.
        builder.Entity<Tournament>()
            .Property(t => t.IsVisible)
            .HasDefaultValue(true);

        // MODE RAPIDE

        // Les tournois existants restent classiques
        // lors de l'ajout de cette propriété.
        builder.Entity<Tournament>()
            .Property(t => t.IsQuickMode)
            .HasDefaultValue(false);

        // Date UTC du lancement réel de la simulation rapide.
        // Null pour les tournois classiques.
        builder.Entity<Tournament>()
            .Property(t => t.QuickStartDate)
            .HasColumnType("timestamp with time zone");

        // Un tournoi rapide doit être officiel, simulé
        // et posséder une date de lancement antérieure
        // à l'échéance de sa simulation.
        // Un tournoi classique ne possède pas de QuickStartDate.
        builder.Entity<Tournament>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Tournaments_QuickMode",
                "(" +
                "\"IsQuickMode\" = FALSE " +
                "AND \"QuickStartDate\" IS NULL" +
                ") OR (" +
                "\"IsQuickMode\" = TRUE " +
                "AND \"IsOfficial\" = TRUE " +
                "AND \"IsSimulated\" = TRUE " +
                "AND \"QuickStartDate\" IS NOT NULL " +
                "AND \"StartDate\" > \"QuickStartDate\"" +
                ")"
            ));

        builder.Entity<TournamentRegistration>()
            .HasOne(r => r.Player)
            .WithMany()
            .HasForeignKey(r => r.PlayerId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<TournamentRegistration>()
            .HasOne(r => r.Tournament)
            .WithMany()
            .HasForeignKey(r => r.TournamentId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        // Empêcher les doubles inscriptions.
        builder.Entity<TournamentRegistration>()
            .HasIndex(r => new
            {
                r.PlayerId,
                r.TournamentId
            })
            .IsUnique();

        builder.Entity<FriendlyMatch>()
            .HasOne(m => m.Creator)
            .WithMany()
            .HasForeignKey(m => m.CreatorId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<FriendlyMatchRegistration>()
            .HasOne(r => r.FriendlyMatch)
            .WithMany()
            .HasForeignKey(r => r.FriendlyMatchId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<FriendlyMatchRegistration>()
            .HasOne(r => r.Player)
            .WithMany()
            .HasForeignKey(r => r.PlayerId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Un joueur ne peut rejoindre qu'une seule fois
        // le même match amical.
        builder.Entity<FriendlyMatchRegistration>()
            .HasIndex(r => new
            {
                r.FriendlyMatchId,
                r.PlayerId
            })
            .IsUnique();

        builder.Entity<FriendlyMatch>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_FriendlyMatches_MaxPlayers",
                "\"MaxPlayers\" BETWEEN 2 AND 128"
            ));

        builder.Entity<Tournament>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Tournaments_MaxPlayers",
                "\"MaxPlayers\" BETWEEN 2 AND 128"
            ));

        // Limiter le nombre de participants fictifs.
        builder.Entity<Tournament>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Tournaments_SimulatedPlayers",
                "\"SimulatedPlayersCount\" >= 0 " +
                "AND \"SimulatedPlayersCount\" <= \"MaxPlayers\""
            ));

        builder.Entity<Tournament>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Tournaments_SimulationOfficial",
                "NOT \"IsSimulated\" OR \"IsOfficial\""
            ));

        // Les scores doivent être positifs ou nuls.
        builder.Entity<Tournament>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Tournaments_Scores",
                "(\"TeamOneScore\" IS NULL OR \"TeamOneScore\" >= 0) " +
                "AND (\"TeamTwoScore\" IS NULL OR \"TeamTwoScore\" >= 0)"
            ));

        // Un tournoi terminé doit avoir un résultat complet.
        builder.Entity<Tournament>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_Tournaments_CompletedResult",
                "(" +
                "\"IsCompleted\" = FALSE " +
                "AND \"TeamOneName\" IS NULL " +
                "AND \"TeamTwoName\" IS NULL " +
                "AND \"TeamOneScore\" IS NULL " +
                "AND \"TeamTwoScore\" IS NULL " +
                "AND \"CompletedAt\" IS NULL" +
                ") OR (" +
                "\"IsCompleted\" = TRUE " +
                "AND \"TeamOneName\" IS NOT NULL " +
                "AND length(btrim(\"TeamOneName\")) > 0 " +
                "AND \"TeamTwoName\" IS NOT NULL " +
                "AND length(btrim(\"TeamTwoName\")) > 0 " +
                "AND \"TeamOneScore\" IS NOT NULL " +
                "AND \"TeamTwoScore\" IS NOT NULL " +
                "AND \"CompletedAt\" IS NOT NULL" +
                ")"
            ));

        builder.Entity<CommunityEvent>()
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(e => e.CreatorId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        // Conserver visibles les événements existants après migration.
        builder.Entity<CommunityEvent>()
            .Property(e => e.IsVisible)
            .HasDefaultValue(true);

        builder.Entity<CommunityEvent>()
            .Property(e => e.Category)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Entity<CommunityEvent>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_CommunityEvents_Category",
                "\"Category\" IN ('Classic', 'Charity')"
            ));

        builder.Entity<CommunityEventRegistration>()
            .HasOne<CommunityEvent>()
            .WithMany()
            .HasForeignKey(r => r.CommunityEventId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CommunityEventRegistration>()
            .HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(r => r.PlayerId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<CommunityEventRegistration>()
            .HasIndex(r => new
            {
                r.CommunityEventId,
                r.PlayerId
            })
            .IsUnique();

        builder.Entity<CommunityEventRegistration>()
            .HasIndex(r => r.PlayerId);

        builder.Entity<CommunityEventActivity>()
            .HasOne<CommunityEvent>()
            .WithMany()
            .HasForeignKey(activity => activity.CommunityEventId)
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<CommunityEventActivity>()
            .HasIndex(activity => new
            {
                activity.CommunityEventId,
                activity.SequenceNumber
            })
            .IsUnique();

        builder.Entity<CommunityEventActivity>()
            .HasIndex(activity => new
            {
                activity.CommunityEventId,
                activity.OccurredAt
            });

        builder.Entity<CommunityEvent>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_CommunityEvents_Dates",
                "\"EndDate\" > \"StartDate\""
            ));

        builder.Entity<CommunityEvent>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_CommunityEvents_Counters",
                "\"SimulatedPlayersCount\" >= 0 " +
                "AND \"SimulatedGamesCount\" >= 0"
            ));

        builder.Entity<CommunityEvent>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_CommunityEvents_Donations",
                "\"DonationGoal\" >= 0 " +
                "AND \"SimulatedDonations\" >= 0"
            ));

        // Seuls les événements officiels peuvent
        // utiliser la simulation automatique.
        builder.Entity<CommunityEvent>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_CommunityEvents_Simulation",
                "NOT \"IsSimulated\" OR \"IsOfficial\""
            ));

        // Un événement terminé doit posséder
        // une date de clôture.
        builder.Entity<CommunityEvent>()
            .ToTable(t => t.HasCheckConstraint(
                "CK_CommunityEvents_Completion",
                "(\"IsCompleted\" = TRUE AND \"CompletedAt\" IS NOT NULL) " +
                "OR (\"IsCompleted\" = FALSE AND \"CompletedAt\" IS NULL)"
            ));
    }
}