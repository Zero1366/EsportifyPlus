using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

/// <summary>Représente un compte utilisateur ASP.NET Core Identity enrichi pour Esportify+.</summary>
/// <remarks>Types de base ou interfaces : IdentityUser.</remarks>
public class AppUser : IdentityUser
{
    /// <summary>Propriété DisplayName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(30, MinimumLength = 3). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string DisplayName { get; set; } = string.Empty;
}