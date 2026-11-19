
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Dtos;

public class CompleteTournamentRequest
{
    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string TeamOneName { get; set; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 1)]
    public string TeamTwoName { get; set; } = string.Empty;

    [Required]
    [Range(0, int.MaxValue)]
    public int? TeamOneScore { get; set; }

    [Required]
    [Range(0, int.MaxValue)]
    public int? TeamTwoScore { get; set; }

    // Durée du match en minutes (facultatif)
    [Range(1, 1440)]
    public int? MatchDurationMinutes { get; set; }

    // Meilleur joueur du match (facultatif)
    [StringLength(100)]
    public string? MvpPlayerName { get; set; }

    // Nombre de manches jouées (facultatif)
    [Range(1, 1000)]
    public int? RoundsPlayed { get; set; }
}
