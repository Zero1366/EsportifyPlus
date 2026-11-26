
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Esportify.Api.Dtos;

/// <summary>Données demandées pour créer ou modifier un match amical.</summary>
public class CreateFriendlyMatchRequest
{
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

    /// <summary>Propriété GameName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(100). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(100)]
    public string GameName { get; set; } = string.Empty;

    /// <summary>Propriété StartDate de type DateTime.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : JsonRequired. Accesseurs déclarés : get, set.</remarks>
    [JsonRequired]
    public DateTime StartDate { get; set; }

    /// <summary>Propriété MaxPlayers de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(2, 128). Accesseurs déclarés : get, set.</remarks>
    [Range(2, 128)]
    public int MaxPlayers { get; set; }
}
