
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

public class TournamentRegistration
{
    public int Id { get; set; }

    [Required]
    public string PlayerId { get; set; } = string.Empty;

    public AppUser Player { get; set; } = null!;

    public int TournamentId { get; set; }

    public Tournament Tournament { get; set; } = null!;

    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;
}
