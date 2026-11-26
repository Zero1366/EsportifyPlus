
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

/// <summary>Représente une entrée du journal d’activité d’un événement.</summary>
public sealed class CommunityEventActivity
{
    /// <summary>Propriété Id de type long.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public long Id { get; set; }

    /// <summary>Propriété CommunityEventId de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int CommunityEventId { get; set; }

    /// <summary>Propriété SequenceNumber de type long.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public long SequenceNumber { get; set; }

    /// <summary>Propriété ActivityType de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(32). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(32)]
    public string ActivityType { get; set; } = string.Empty;

    /// <summary>Propriété Description de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(400). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(400)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Propriété Amount de type decimal.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Range(0, 100000000). Accesseurs déclarés : get, set.</remarks>
    [Range(0, 100000000)]
    public decimal Amount { get; set; }

    /// <summary>Propriété OccurredAt de type DateTime.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime OccurredAt { get; set; }
}
