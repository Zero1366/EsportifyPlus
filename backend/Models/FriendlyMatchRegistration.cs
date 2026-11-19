
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

public class FriendlyMatchRegistration
{
    public int Id { get; set; }

    // Match amical concerné.
    public int FriendlyMatchId { get; set; }

    public FriendlyMatch FriendlyMatch { get; set; } = null!;

    // Joueur inscrit.
    [Required]
    public string PlayerId { get; set; } = string.Empty;

    public AppUser Player { get; set; } = null!;

    // Date d'inscription en UTC.
    public DateTime JoinedAt { get; set; } = DateTime.UtcNow;
}
