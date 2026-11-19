using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Esportify.Api.Models;

public class AppUser : IdentityUser
{
    [Required]
    [StringLength(30, MinimumLength = 3)]
    public string DisplayName { get; set; } = string.Empty;
}