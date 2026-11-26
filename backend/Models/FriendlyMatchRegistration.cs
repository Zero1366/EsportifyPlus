
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

/// <summary>Représente l’inscription d’un joueur à un match amical.</summary>
public class FriendlyMatchRegistration
{
    /// <summary>Propriété Id de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int Id { get; set; }

    // Match amical concerné.
    /// <summary>Propriété FriendlyMatchId de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int FriendlyMatchId { get; set; }

    /// <summary>Propriété FriendlyMatch de type FriendlyMatch.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public FriendlyMatch FriendlyMatch { get; set; } = null!;

    // Joueur inscrit.
    /// <summary>Propriété PlayerId de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required. Accesseurs déclarés : get, set.</remarks>
    [Required]
    public string PlayerId { get; set; } = string.Empty;

    /// <summary>Propriété Player de type AppUser.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public AppUser Player { get; set; } = null!;

    // Date d'inscription en UTC.
    /// <summary>Propriété JoinedAt de type DateTime.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}
