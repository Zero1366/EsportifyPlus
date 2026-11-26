using System.Security.Claims;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace Esportify.Api.Pages;

/// <summary>Modèle Razor de la page d’administration.</summary>
/// <remarks>Attributs déclarés : Authorize(Roles = "Admin"). Types de base ou interfaces : PageModel.</remarks>
[Authorize(Roles = "Admin")]
public class AdministrationModel : PageModel
{
    /// <summary>Champ _notesService de type ProjectNotesService.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly ProjectNotesService _notesService;

    /// <summary>Initialise une instance de AdministrationModel avec les dépendances indiquées par la signature.</summary>
    /// <param name="notesService">Paramètre notesService de type ProjectNotesService.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public AdministrationModel(ProjectNotesService notesService)
    {
        _notesService = notesService;
    }

    /// <summary>Propriété Notes de type List&lt;ProjectNote&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public List<ProjectNote> Notes { get; private set; } = [];

    /// <summary>Propriété CurrentAdminId de type string?.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string? CurrentAdminId { get; private set; }

    /// <summary>Opération : OnGetAsync (AdministrationModel).</summary>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : FindFirstValue, IsNullOrWhiteSpace, ThrowIfCancellationRequested, GetAll.</remarks>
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