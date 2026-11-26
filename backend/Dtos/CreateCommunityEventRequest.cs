using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Esportify.Api.Dtos;

/// <summary>Données demandées pour créer un événement communautaire.</summary>
public class CreateCommunityEventRequest
{
    /// <summary>Propriété Name de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(120, MinimumLength = 3). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(120, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Propriété Description de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(1000, MinimumLength = 10). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(1000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Propriété Category de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required. Accesseurs déclarés : get, set.</remarks>
    [Required]
    public string Category { get; set; } = "Classic";

    // En mode rapide, les dates sont calculees par le serveur.
    // En mode normal, le service exige deux dates UTC valides.
    /// <summary>Propriété StartDate de type DateTime?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime? StartDate { get; set; }

    /// <summary>Propriété EndDate de type DateTime?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime? EndDate { get; set; }

    /// <summary>Propriété IsOfficial de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : JsonRequired. Accesseurs déclarés : get, set.</remarks>
    [JsonRequired]
    public bool IsOfficial { get; set; }

    /// <summary>Propriété IsSimulated de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : JsonRequired. Accesseurs déclarés : get, set.</remarks>
    [JsonRequired]
    public bool IsSimulated { get; set; }

    // null et false desactivent le mode rapide (compatibilite des anciens JSON).
    /// <summary>Propriété IsQuick de type bool?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool? IsQuick { get; set; }

    /// <summary>Propriété CharityCause de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : StringLength(200). Accesseurs déclarés : get, set.</remarks>
    [StringLength(200)]
    public string? CharityCause { get; set; }

    /// <summary>Propriété DonationGoal de type decimal.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(0, 100000000). Accesseurs déclarés : get, set.</remarks>
    [Range(0, 100000000)]
    public decimal DonationGoal { get; set; }

    /// <summary>Propriété SimulatedDonations de type decimal.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(0, 100000000). Accesseurs déclarés : get, set.</remarks>
    [Range(0, 100000000)]
    public decimal SimulatedDonations { get; set; }

    /// <summary>Propriété SimulatedPlayersCount de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(0, int.MaxValue). Accesseurs déclarés : get, set.</remarks>
    [Range(0, int.MaxValue)]
    public int SimulatedPlayersCount { get; set; }

    /// <summary>Propriété SimulatedGamesCount de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(0, int.MaxValue). Accesseurs déclarés : get, set.</remarks>
    [Range(0, int.MaxValue)]
    public int SimulatedGamesCount { get; set; }
}