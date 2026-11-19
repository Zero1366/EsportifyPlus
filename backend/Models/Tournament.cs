using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

public class Tournament
{
    public int Id { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    // Tournoi classique : date de début.
    // Simulation rapide : date de fin prévue.
    public DateTime StartDate { get; set; }

    [Range(2, 128)]
    public int MaxPlayers { get; set; }

    [Required]
    public string AdminId { get; set; } = string.Empty;

    public AppUser Admin { get; set; } = null!;

    public bool IsOfficial { get; set; } = true;

    // Mode simulation
    public bool IsSimulated { get; set; }

    // Identifie explicitement une démonstration rapide.
    public bool IsQuickMode { get; set; }

    // Début réel de la simulation rapide (UTC).
    // Null pour les tournois classiques.
    public DateTime? QuickStartDate { get; set; }

    // Nombre de participants fictifs
    [Range(0, 128)]
    public int SimulatedPlayersCount { get; set; }

    // Résultat définitif
    public bool IsCompleted { get; set; }

    // Un tournoi masqué reste enregistré en base et accessible
    // à son créateur et à l'administration pour sa gestion.
    public bool IsVisible { get; set; } = true;

    [StringLength(100)]
    public string? TeamOneName { get; set; }

    [StringLength(100)]
    public string? TeamTwoName { get; set; }

    [Range(0, int.MaxValue)]
    public int? TeamOneScore { get; set; }

    [Range(0, int.MaxValue)]
    public int? TeamTwoScore { get; set; }

    public DateTime? CompletedAt { get; set; }

    [Range(1, 1440)]
    public int? MatchDurationMinutes { get; set; }

    [StringLength(100)]
    public string? MvpPlayerName { get; set; }

    [Range(1, 1000)]
    public int? RoundsPlayed { get; set; }
}