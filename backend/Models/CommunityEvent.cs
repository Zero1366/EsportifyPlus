using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

public class CommunityEvent
{
    public int Id { get; set; }

    [Required]
    [StringLength(120, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    public CommunityEventCategory Category { get; set; }

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    // Seuls les administrateurs peuvent créer des événements officiels.
    public bool IsOfficial { get; set; }

    // La simulation automatique est réservée aux événements officiels.
    public bool IsSimulated { get; set; }

    // Conservé en base pour appliquer les règles du mode rapide.
    public bool IsQuick { get; set; }

    // Un événement masqué reste enregistré en base et accessible
    // à son créateur et à l'administration pour sa gestion.
    public bool IsVisible { get; set; } = true;

    [Required]
    public string CreatorId { get; set; } = string.Empty;

    [StringLength(200)]
    public string? CharityCause { get; set; }

    // Montants fictifs : aucun paiement réel.
    [Range(0, 100000000)]
    public decimal DonationGoal { get; set; }

    [Range(0, 100000000)]
    public decimal SimulatedDonations { get; set; }

    [Range(0, int.MaxValue)]
    public int SimulatedPlayersCount { get; set; }

    [Range(0, int.MaxValue)]
    public int SimulatedGamesCount { get; set; }

    public bool IsCompleted { get; set; }

    public DateTime? CompletedAt { get; set; }
}

public enum CommunityEventCategory
{
    Classic,
    Charity
}