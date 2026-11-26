
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

/// <summary>Représente un match amical et sa capacité de participation.</summary>
public class FriendlyMatch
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

    /// <summary>Propriété GameName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(100). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(100)]
    public string GameName { get; set; } = string.Empty;

    /// <summary>Propriété StartDate de type DateTime.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime StartDate { get; set; }

    /// <summary>Propriété MaxPlayers de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(2, 128). Accesseurs déclarés : get, set.</remarks>
    [Range(2, 128)]
    public int MaxPlayers { get; set; }

    /// <summary>Propriété CreatorId de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required. Accesseurs déclarés : get, set.</remarks>
    [Required]
    public string CreatorId { get; set; } = string.Empty;

    /// <summary>Propriété Creator de type AppUser.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public AppUser Creator { get; set; } = null!;
}
