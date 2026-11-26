using Esportify.Api.Models;
using LiteDB;

namespace Esportify.Api.Services;

/// <summary>Gère les notes de projet persistées dans LiteDB.</summary>
public class ProjectNotesService
{
    /// <summary>Constante CollectionName de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private const string CollectionName = "project_notes";
    /// <summary>Constante MaxTitleLength de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 100.</remarks>
    private const int MaxTitleLength = 100;
    /// <summary>Constante MaxContentLength de type int.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Valeur littérale déclarée : 5000.</remarks>
    private const int MaxContentLength = 5000;

    /// <summary>Champ _databasePath de type string.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly string _databasePath;

    /// <summary>Initialise une instance de ProjectNotesService avec les dépendances indiquées par la signature.</summary>
    /// <param name="environment">Paramètre environment de type IHostEnvironment.</param>
    /// <param name="configuration">Paramètre configuration de type IConfiguration.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public ProjectNotesService(
        IHostEnvironment environment,
        IConfiguration configuration)
    {
        _databasePath = ResolveDatabasePath(
            environment,
            configuration);

        var directory = Path.GetDirectoryName(_databasePath);

        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new InvalidOperationException(
                "Dossier de stockage LiteDB invalide.");
        }

        Directory.CreateDirectory(directory);
    }

    /// <summary>Opération : ResolveDatabasePath (ProjectNotesService).</summary>
    /// <param name="environment">Paramètre environment de type IHostEnvironment.</param>
    /// <param name="configuration">Paramètre configuration de type IConfiguration.</param>
    /// <returns>Résultat de type string.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : IsEnvironment, ResolveTestDatabasePath, IsNullOrWhiteSpace, Combine, IsPathFullyQualified, GetFullPath.</remarks>
    private static string ResolveDatabasePath(
        IHostEnvironment environment,
        IConfiguration configuration)
    {
        var configuredPath =
            configuration["ProjectNotes:DatabasePath"];

        if (environment.IsEnvironment("Testing"))
        {
            return ResolveTestDatabasePath(configuredPath);
        }

        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            return Path.Combine(
                environment.ContentRootPath,
                "App_Data",
                "nosql",
                "project_notes.db");
        }

        if (!Path.IsPathFullyQualified(configuredPath))
        {
            throw new InvalidOperationException(
                "Le chemin LiteDB configuré doit être absolu.");
        }

        return Path.GetFullPath(configuredPath);
    }

    /// <summary>Opération : ResolveTestDatabasePath (ProjectNotesService).</summary>
    /// <param name="configuredPath">Paramètre configuredPath de type string?.</param>
    /// <returns>Résultat de type string.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : IsNullOrWhiteSpace, IsPathFullyQualified, GetFullPath, GetTempPath, GetRelativePath, IsPathRooted, StartsWith.</remarks>
    private static string ResolveTestDatabasePath(
        string? configuredPath)
    {
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            throw new InvalidOperationException(
                "Le chemin LiteDB de test est obligatoire.");
        }

        if (!Path.IsPathFullyQualified(configuredPath))
        {
            throw new InvalidOperationException(
                "Le chemin LiteDB de test doit être absolu.");
        }

        var testPath = Path.GetFullPath(configuredPath);
        var temporaryRoot = Path.GetFullPath(Path.GetTempPath());

        var relative = Path.GetRelativePath(
            temporaryRoot,
            testPath);

        if (relative == "." ||
            relative == ".." ||
            Path.IsPathRooted(relative) ||
            relative.StartsWith(
                ".." + Path.DirectorySeparatorChar,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "LiteDB de test doit être dans " +
                "le répertoire temporaire.");
        }

        return testPath;
    }

    /// <summary>Récupère les notes de projet.</summary>
    /// <returns>Résultat de type List&lt;ProjectNote&gt;.</returns>
    /// <remarks>Appels observés dans la syntaxe : GetCollection, ToList, ThenBy, OrderByDescending, FindAll.</remarks>
    public List<ProjectNote> GetAll()
    {
        using var database = new LiteDatabase(_databasePath);

        var collection =
            database.GetCollection<ProjectNote>(CollectionName);

        return collection.FindAll()
            .OrderByDescending(note => note.CreatedAtUtc)
            .ThenBy(note => note.Id)
            .ToList();
    }

    /// <summary>Crée une note de projet.</summary>
    /// <param name="title">Paramètre title de type string.</param>
    /// <param name="content">Paramètre content de type string.</param>
    /// <returns>Résultat de type ProjectNote.</returns>
    /// <remarks>Appels observés dans la syntaxe : IsNullOrWhiteSpace, Trim, GetCollection, Insert.</remarks>
    public ProjectNote Create(string title, string content)
    {
        if (string.IsNullOrWhiteSpace(title) ||
            string.IsNullOrWhiteSpace(content))
        {
            throw new ArgumentException(
                "Le titre et le contenu sont obligatoires.");
        }

        title = title.Trim();
        content = content.Trim();

        if (title.Length > MaxTitleLength)
        {
            throw new ArgumentException(
                "Le titre ne doit pas dépasser 100 caractères.");
        }

        if (content.Length > MaxContentLength)
        {
            throw new ArgumentException(
                "Le contenu ne doit pas dépasser 5000 caractères.");
        }

        var note = new ProjectNote
        {
            Title = title,
            Content = content,
            CreatedAtUtc = DateTime.UtcNow
        };

        using var database = new LiteDatabase(_databasePath);

        var collection =
            database.GetCollection<ProjectNote>(CollectionName);

        collection.Insert(note);

        return note;
    }

    /// <summary>Supprime une note de projet à partir de son identifiant.</summary>
    /// <param name="id">Paramètre id de type Guid.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Appels observés dans la syntaxe : GetCollection, Delete.</remarks>
    public bool Delete(Guid id)
    {
        if (id == Guid.Empty)
        {
            return false;
        }

        using var database = new LiteDatabase(_databasePath);

        var collection =
            database.GetCollection<ProjectNote>(CollectionName);

        return collection.Delete(new BsonValue(id));
    }
}