
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Dtos;

/// <summary>Données de clôture et de résultat d’un tournoi.</summary>
public class CompleteTournamentRequest
{
    /// <summary>Propriété TeamOneName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(100, MinimumLength = 1). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string TeamOneName { get; set; } = string.Empty;

    /// <summary>Propriété TeamTwoName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(100, MinimumLength = 1). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string TeamTwoName { get; set; } = string.Empty;

    /// <summary>Propriété TeamOneScore de type int?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; Range(0, int.MaxValue). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [Range(0, int.MaxValue)]
    public int? TeamOneScore { get; set; }

    /// <summary>Propriété TeamTwoScore de type int?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; Range(0, int.MaxValue). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [Range(0, int.MaxValue)]
    public int? TeamTwoScore { get; set; }

    // Durée du match en minutes (facultatif)
    /// <summary>Propriété MatchDurationMinutes de type int?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(1, 1440). Accesseurs déclarés : get, set.</remarks>
    [Range(1, 1440)]
    public int? MatchDurationMinutes { get; set; }

    // Meilleur joueur du match (facultatif)
    /// <summary>Propriété MvpPlayerName de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : StringLength(100). Accesseurs déclarés : get, set.</remarks>
    [StringLength(100)]
    public string? MvpPlayerName { get; set; }

    // Nombre de manches jouées (facultatif)
    /// <summary>Propriété RoundsPlayed de type int?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(1, 1000). Accesseurs déclarés : get, set.</remarks>
    [Range(1, 1000)]
    public int? RoundsPlayed { get; set; }
}
