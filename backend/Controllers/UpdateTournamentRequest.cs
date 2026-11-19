using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Dtos;

public class UpdateTournamentRequest
{
    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Required]
    public DateTime? StartDate { get; set; }

    [Range(2, 128)]
    public int MaxPlayers { get; set; }
}