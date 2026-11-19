
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

public sealed class CommunityEventActivity
{
    public long Id { get; set; }

    public int CommunityEventId { get; set; }

    public long SequenceNumber { get; set; }

    [Required]
    [StringLength(32)]
    public string ActivityType { get; set; } = string.Empty;

    [Required]
    [StringLength(400)]
    public string Description { get; set; } = string.Empty;

    [Range(0, 100000000)]
    public decimal Amount { get; set; }

    public DateTime OccurredAt { get; set; }
}
