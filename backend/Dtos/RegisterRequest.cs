
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Dtos;

public class RegisterRequest
{
    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string DisplayName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Password { get; set; } = string.Empty;
}
