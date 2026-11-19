using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

public sealed class CommunityEventRegistration
{
    public int Id { get; set; }

    public int CommunityEventId { get; set; }

    [Required]
    public string PlayerId { get; set; } = string.Empty;

    public DateTime RegisteredAt { get; set; }
}
