
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Dtos;

/// <summary>Données reçues par le point d’entrée de création de compte.</summary>
public class RegisterRequest
{
    /// <summary>Propriété DisplayName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(30, MinimumLength = 3). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string DisplayName { get; set; } = string.Empty;

    /// <summary>Propriété Email de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; EmailAddress ; StringLength(256). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    /// <summary>Propriété Password de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required. Accesseurs déclarés : get, set.</remarks>
    [Required]
    public string Password { get; set; } = string.Empty;
}
