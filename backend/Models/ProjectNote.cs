namespace Esportify.Api.Models;

/// <summary>Représente une note de projet stockée par le service de notes.</summary>
public class ProjectNote
{
    /// <summary>Propriété Id de type Guid.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>Propriété Title de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string Title { get; set; } = string.Empty;

    /// <summary>Propriété Content de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public string Content { get; set; } = string.Empty;

    /// <summary>Propriété CreatedAtUtc de type DateTime.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}