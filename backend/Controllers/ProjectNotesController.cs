using System.ComponentModel.DataAnnotations;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Esportify.Api.Controllers;

[ApiController]
[Route("api/project-notes")]
[Authorize(Roles = "Admin")]
public sealed class ProjectNotesController : ControllerBase
{
    private readonly ProjectNotesService _service;

    public ProjectNotesController(ProjectNotesService service)
    {
        _service = service;
    }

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

public sealed class CreateProjectNoteRequest
{
    public const int MaximumTitleLength = 100;
    public const int MaximumContentLength = 5000;

    [Required]
    [StringLength(MaximumTitleLength)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(MaximumContentLength)]
    public string Content { get; set; } = string.Empty;
}