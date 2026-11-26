using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

/// <summary>Représente un événement communautaire et ses paramètres.</summary>
public class CommunityEvent
{
    /// <summary>Propriété Id de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public int Id { get; set; }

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

    /// <summary>Propriété Category de type CommunityEventCategory.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public CommunityEventCategory Category { get; set; }

    /// <summary>Propriété StartDate de type DateTime.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime StartDate { get; set; }

    /// <summary>Propriété EndDate de type DateTime.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime EndDate { get; set; }

    // Seuls les administrateurs peuvent créer des événements officiels.
    /// <summary>Propriété IsOfficial de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsOfficial { get; set; }

    // La simulation automatique est réservée aux événements officiels.
    /// <summary>Propriété IsSimulated de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsSimulated { get; set; }

    // Conservé en base pour appliquer les règles du mode rapide.
    /// <summary>Propriété IsQuick de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsQuick { get; set; }

    // Un événement masqué reste enregistré en base et accessible
    // à son créateur et à l'administration pour sa gestion.
    /// <summary>Propriété IsVisible de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsVisible { get; set; } = true;

    /// <summary>Propriété CreatorId de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required. Accesseurs déclarés : get, set.</remarks>
    [Required]
    public string CreatorId { get; set; } = string.Empty;

    /// <summary>Propriété CharityCause de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : StringLength(200). Accesseurs déclarés : get, set.</remarks>
    [StringLength(200)]
    public string? CharityCause { get; set; }

    // Montants fictifs : aucun paiement réel.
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

    /// <summary>Propriété IsCompleted de type bool.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public bool IsCompleted { get; set; }

    /// <summary>Propriété CompletedAt de type DateTime?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime? CompletedAt { get; set; }
}

/// <summary>Énumération CommunityEventCategory.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public enum CommunityEventCategory
{
    /// <summary>Valeur Classic de l’énumération CommunityEventCategory.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    Classic,
    /// <summary>Valeur Charity de l’énumération CommunityEventCategory.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    Charity
}