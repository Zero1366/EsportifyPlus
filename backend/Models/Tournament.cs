using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

/// <summary>Représente un tournoi, ses paramètres, son état, sa visibilité et ses résultats.</summary>
public class Tournament
{
    /// <summary>Propriété Id de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int Id { get; set; }

    /// <summary>Propriété Name de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(100, MinimumLength = 3). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Propriété Description de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(1000, MinimumLength = 10). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(1000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    // Tournoi classique : date de début.
    // Simulation rapide : date de fin prévue.
    /// <summary>Propriété StartDate de type DateTime.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime StartDate { get; set; }

    /// <summary>Propriété MaxPlayers de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(2, 128). Accesseurs déclarés : get, set.</remarks>
    [Range(2, 128)]
    public int MaxPlayers { get; set; }

    /// <summary>Propriété AdminId de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required. Accesseurs déclarés : get, set.</remarks>
    [Required]
    public string AdminId { get; set; } = string.Empty;

    /// <summary>Propriété Admin de type AppUser.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public AppUser Admin { get; set; } = null!;

    /// <summary>Propriété IsOfficial de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsOfficial { get; set; } = true;

    // Mode simulation
    /// <summary>Propriété IsSimulated de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsSimulated { get; set; }

    // Identifie explicitement une démonstration rapide.
    /// <summary>Propriété IsQuickMode de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsQuickMode { get; set; }

    // Début réel de la simulation rapide (UTC).
    // Null pour les tournois classiques.
    /// <summary>Propriété QuickStartDate de type DateTime?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime? QuickStartDate { get; set; }

    // Nombre de participants fictifs
    /// <summary>Propriété SimulatedPlayersCount de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(0, 128). Accesseurs déclarés : get, set.</remarks>
    [Range(0, 128)]
    public int SimulatedPlayersCount { get; set; }

    // Résultat définitif
    /// <summary>Propriété IsCompleted de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsCompleted { get; set; }

    // Un tournoi masqué reste enregistré en base et accessible
    // à son créateur et à l'administration pour sa gestion.
    /// <summary>Propriété IsVisible de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsVisible { get; set; } = true;

    /// <summary>Propriété TeamOneName de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : StringLength(100). Accesseurs déclarés : get, set.</remarks>
    [StringLength(100)]
    public string? TeamOneName { get; set; }

    /// <summary>Propriété TeamTwoName de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : StringLength(100). Accesseurs déclarés : get, set.</remarks>
    [StringLength(100)]
    public string? TeamTwoName { get; set; }

    /// <summary>Propriété TeamOneScore de type int?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(0, int.MaxValue). Accesseurs déclarés : get, set.</remarks>
    [Range(0, int.MaxValue)]
    public int? TeamOneScore { get; set; }

    /// <summary>Propriété TeamTwoScore de type int?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(0, int.MaxValue). Accesseurs déclarés : get, set.</remarks>
    [Range(0, int.MaxValue)]
    public int? TeamTwoScore { get; set; }

    /// <summary>Propriété CompletedAt de type DateTime?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime? CompletedAt { get; set; }

    /// <summary>Propriété MatchDurationMinutes de type int?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(1, 1440). Accesseurs déclarés : get, set.</remarks>
    [Range(1, 1440)]
    public int? MatchDurationMinutes { get; set; }

    /// <summary>Propriété MvpPlayerName de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : StringLength(100). Accesseurs déclarés : get, set.</remarks>
    [StringLength(100)]
    public string? MvpPlayerName { get; set; }

    /// <summary>Propriété RoundsPlayed de type int?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(1, 1000). Accesseurs déclarés : get, set.</remarks>
    [Range(1, 1000)]
    public int? RoundsPlayed { get; set; }
}