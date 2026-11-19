
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

public class FriendlyMatch
{
    public int Id { get; set; }

    [Required]
    [StringLength(100, MinimumLength = 3)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(1000, MinimumLength = 10)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string GameName { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    [Range(2, 128)]
    public int MaxPlayers { get; set; }

    [Required]
    public string CreatorId { get; set; } = string.Empty;

    public AppUser Creator { get; set; } = null!;
}
