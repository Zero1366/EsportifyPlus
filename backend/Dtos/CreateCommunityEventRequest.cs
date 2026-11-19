using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Esportify.Api.Dtos;

public class CreateCommunityEventRequest
{
    [Required]
    [StringLength(120, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public string Category { get; set; } = "Classic";

    // En mode rapide, les dates sont calculees par le serveur.
    // En mode normal, le service exige deux dates UTC valides.
    public DateTime? StartDate { get; set; }

    public DateTime? EndDate { get; set; }

    [JsonRequired]
    public bool IsOfficial { get; set; }

    [JsonRequired]
    public bool IsSimulated { get; set; }

    // null et false desactivent le mode rapide (compatibilite des anciens JSON).
    public bool? IsQuick { get; set; }

    [StringLength(200)]
    public string? CharityCause { get; set; }

    [Range(0, 100000000)]
    public decimal DonationGoal { get; set; }

    [Range(0, 100000000)]
    public decimal SimulatedDonations { get; set; }

    [Range(0, int.MaxValue)]
    public int SimulatedPlayersCount { get; set; }

    [Range(0, int.MaxValue)]
    public int SimulatedGamesCount { get; set; }
}