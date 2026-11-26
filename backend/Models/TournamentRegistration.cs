
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

/// <summary>Représente l’association entre un joueur et un tournoi.</summary>
public class TournamentRegistration
{
    /// <summary>Propriété Id de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int Id { get; set; }

    /// <summary>Propriété PlayerId de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required. Accesseurs déclarés : get, set.</remarks>
    [Required]
    public string PlayerId { get; set; } = string.Empty;

    /// <summary>Propriété Player de type AppUser.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public AppUser Player { get; set; } = null!;

    /// <summary>Propriété TournamentId de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int TournamentId { get; set; }

    /// <summary>Propriété Tournament de type Tournament.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public Tournament Tournament { get; set; } = null!;

    /// <summary>Propriété RegisteredAt de type DateTime.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
}
