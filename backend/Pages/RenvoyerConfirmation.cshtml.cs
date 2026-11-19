using System.ComponentModel.DataAnnotations;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging.Abstractions;

namespace Esportify.Api.Pages;

public sealed class RenvoyerConfirmationModel : PageModel
{
    private const string SubmittedKey = "ConfirmationRequestSubmitted";

    private readonly UserManager<AppUser> _users;
    private readonly EmailConfirmationService _confirmation;
    private readonly ILogger<RenvoyerConfirmationModel> _logger;

    public RenvoyerConfirmationModel(
        UserManager<AppUser> users,
        EmailConfirmationService confirmation,
        ILogger<RenvoyerConfirmationModel>? logger = null)
    {
        _users = users;
        _confirmation = confirmation;
        _logger = logger ?? NullLogger<RenvoyerConfirmationModel>.Instance;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public bool Submitted { get; private set; }

    public sealed class InputModel
    {
        [Required(ErrorMessage = "L'adresse e-mail est obligatoire.")]
        [EmailAddress(ErrorMessage = "Adresse e-mail invalide.")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;
    }

    public void OnGet()
    {
        Submitted = TempData[SubmittedKey] is true;
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var cancellationToken = HttpContext.RequestAborted;
        cancellationToken.ThrowIfCancellationRequested();

        var user = await _users.FindByEmailAsync(Input.Email.Trim());
        cancellationToken.ThrowIfCancellationRequested();

        if (user is not null && !user.EmailConfirmed)
        {
            try
            {
                await _confirmation.SendAsync(user, cancellationToken);
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                // Ne pas révéler l'existence du compte dans la réponse.
                _logger.LogWarning(
                    exception,
                    "Échec du renvoi de confirmation par e-mail.");
            }
        }

        TempData[SubmittedKey] = true;
        return RedirectToPage("/RenvoyerConfirmation");
    }
}