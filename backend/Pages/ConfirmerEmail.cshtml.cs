using System.Text;
using Esportify.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;

namespace Esportify.Api.Pages;

public sealed class ConfirmerEmailModel : PageModel
{
    private const string IncompleteLinkMessage =
        "Le lien de confirmation est incomplet ou invalide.";

    private const string InvalidLinkMessage =
        "Ce lien de confirmation est invalide ou expiré.";

    private readonly UserManager<AppUser> _users;

    public ConfirmerEmailModel(UserManager<AppUser> users)
    {
        _users = users;
    }

    [BindProperty(SupportsGet = true)]
    public string? UserId { get; set; }

    [BindProperty(SupportsGet = true)]
    public string? Code { get; set; }

    public string? Message { get; private set; }

    public bool IsConfirmed { get; private set; }

    public bool CanConfirm =>
        !string.IsNullOrWhiteSpace(UserId) &&
        !string.IsNullOrWhiteSpace(Code);

    public void OnGet()
    {
        if (!CanConfirm)
        {
            Message = IncompleteLinkMessage;
        }
    }

    public async Task<IActionResult> OnPostConfirmAsync()
    {
        if (!CanConfirm)
        {
            Message = IncompleteLinkMessage;
            return Page();
        }

        var user = await _users.FindByIdAsync(UserId!);

        if (user is null)
        {
            Message = InvalidLinkMessage;
            return Page();
        }

        try
        {
            var tokenBytes = WebEncoders.Base64UrlDecode(Code!);
            var token = Encoding.UTF8.GetString(tokenBytes);

            var result = await _users.ConfirmEmailAsync(user, token);

            IsConfirmed = result.Succeeded;
            Message = IsConfirmed
                ? "Adresse e-mail confirmée. Vous pouvez maintenant vous connecter."
                : "Ce lien de confirmation est invalide ou expiré. Demandez-en un nouveau.";
        }
        catch (Exception exception) when (exception is FormatException or ArgumentException)
        {
            Message = InvalidLinkMessage;
        }

        return Page();
    }
}