using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

/// <summary>Représente l’inscription d’un joueur à un événement communautaire.</summary>
public sealed class CommunityEventRegistration
{
    /// <summary>Propriété Id de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int Id { get; set; }

    /// <summary>Propriété CommunityEventId de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int CommunityEventId { get; set; }

    /// <summary>Propriété PlayerId de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required. Accesseurs déclarés : get, set.</remarks>
    [Required]
    public string PlayerId { get; set; } = string.Empty;

    /// <summary>Propriété RegisteredAt de type DateTime.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime RegisteredAt { get; set; }
}
