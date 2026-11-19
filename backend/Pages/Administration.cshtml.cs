using System.Security.Claims;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Esportify.Api.Pages;

[Authorize(Roles = "Admin")]
public class AdministrationModel : PageModel
{
    private readonly ProjectNotesService _notesService;

    public AdministrationModel(ProjectNotesService notesService)
    {
        _notesService = notesService;
    }

    public List<ProjectNote> Notes { get; private set; } = [];

    public string? CurrentAdminId { get; private set; }

    public Task OnGetAsync(CancellationToken cancellationToken)
    {
        Response.Headers.CacheControl = "no-store";
        CurrentAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrWhiteSpace(CurrentAdminId))
        {
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        cancellationToken.ThrowIfCancellationRequested();
        Notes = _notesService.GetAll();

        return Task.CompletedTask;
    }
}