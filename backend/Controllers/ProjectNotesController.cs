using System.ComponentModel.DataAnnotations;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Esportify.Api.Controllers;

/// <summary>Expose la consultation, la création et la suppression de notes réservées aux administrateurs.</summary>
/// <remarks>Attributs déclarés : ApiController ; Route("api/project-notes") ; Authorize(Roles = "Admin"). Types de base ou interfaces : ControllerBase.</remarks>
[ApiController]
[Route("api/project-notes")]
[Authorize(Roles = "Admin")]
public sealed class ProjectNotesController : ControllerBase
{
    /// <summary>Champ _service de type ProjectNotesService.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly ProjectNotesService _service;

    /// <summary>Initialise une instance de ProjectNotesController avec les dépendances indiquées par la signature.</summary>
    /// <param name="service">Paramètre service de type ProjectNotesService.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public ProjectNotesController(ProjectNotesService service)
    {
        _service = service;
    }

    /// <summary>Retourne les notes avec identifiant, titre, contenu et date UTC de création.</summary>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpGet. Appels observés dans la syntaxe : ToList, Select, GetAll, Ok.</remarks>
    [HttpGet]
    public IActionResult GetAll()
    {
        var notes = _service.GetAll()
            .Select(note => new
            {
                note.Id,
                note.Title,
                note.Content,
                note.CreatedAtUtc
            })
            .ToList();

        return Ok(notes);
    }

    /// <summary>Valide le titre et le contenu avant de créer une note et retourne le statut HTTP 201.</summary>
    /// <param name="request">Données de la requête (CreateProjectNoteRequest?).</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpPost ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : BadRequest, IsNullOrWhiteSpace, Create, StatusCode.</remarks>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(
        [FromBody] CreateProjectNoteRequest? request)
    {
        if (request is null)
        {
            return BadRequest(new
            {
                Message = "Les informations de la note sont obligatoires."
            });
        }

        var title = request.Title?.Trim();
        var content = request.Content?.Trim();

        if (string.IsNullOrWhiteSpace(title) ||
            string.IsNullOrWhiteSpace(content))
        {
            return BadRequest(new
            {
                Message = "Le titre et le contenu sont obligatoires."
            });
        }

        if (title.Length > CreateProjectNoteRequest.MaximumTitleLength)
        {
            return BadRequest(new
            {
                Message = "Le titre ne peut pas dépasser 100 caractères."
            });
        }

        if (content.Length > CreateProjectNoteRequest.MaximumContentLength)
        {
            return BadRequest(new
            {
                Message = "Le contenu ne peut pas dépasser 5 000 caractères."
            });
        }

        var note = _service.Create(title, content);

        return StatusCode(StatusCodes.Status201Created, new
        {
            Message = "Note créée avec succès.",
            note.Id,
            note.Title,
            note.Content,
            note.CreatedAtUtc
        });
    }

    /// <summary>Valide l’identifiant de la note et retourne 204 après suppression ou 404 si elle est introuvable.</summary>
    /// <param name="id">Paramètre id de type Guid.</param>
    /// <returns>Résultat HTTP produit par l’action.</returns>
    /// <remarks>Attributs déclarés : HttpDelete("{id:guid}") ; ValidateAntiForgeryToken. Appels observés dans la syntaxe : BadRequest, Delete, NotFound, NoContent.</remarks>
    [HttpDelete("{id:guid}")]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(Guid id)
    {
        if (id == Guid.Empty)
        {
            return BadRequest(new
            {
                Message = "Identifiant de note invalide."
            });
        }

        if (!_service.Delete(id))
        {
            return NotFound(new
            {
                Message = "Note introuvable."
            });
        }

        return NoContent();
    }
}

/// <summary>Composant C# CreateProjectNoteRequest.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public sealed class CreateProjectNoteRequest
{
    /// <summary>Longueur maximale du titre d’une note : 100 caractères.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 100.</remarks>
    public const int MaximumTitleLength = 100;
    /// <summary>Longueur maximale du contenu d’une note : 5 000 caractères.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 5000.</remarks>
    public const int MaximumContentLength = 5000;

    /// <summary>Propriété Title de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(MaximumTitleLength). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(MaximumTitleLength)]
    public string Title { get; set; } = string.Empty;

    /// <summary>Propriété Content de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Required ; StringLength(MaximumContentLength). Accesseurs déclarés : get, set.</remarks>
    [Required]
    [StringLength(MaximumContentLength)]
    public string Content { get; set; } = string.Empty;
}