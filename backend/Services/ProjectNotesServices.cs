using Esportify.Api.Models;
using LiteDB;

namespace Esportify.Api.Services;

public class ProjectNotesService
{
    private const string CollectionName = "project_notes";
    private const int MaxTitleLength = 100;
    private const int MaxContentLength = 5000;

    private readonly string _databasePath;

    public ProjectNotesService(
        IHostEnvironment environment,
        IConfiguration configuration)
    {
        if (environment.IsEnvironment("Testing"))
        {
            var configuredPath = configuration["ProjectNotes:DatabasePath"];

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
            var relative = Path.GetRelativePath(temporaryRoot, testPath);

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

            _databasePath = testPath;
        }
        else
        {
            _databasePath = Path.Combine(
                environment.ContentRootPath,
                "App_Data",
                "nosql",
                "project_notes.db");
        }

        var directory = Path.GetDirectoryName(_databasePath);

        if (string.IsNullOrWhiteSpace(directory))
        {
            throw new InvalidOperationException(
                "Dossier de stockage LiteDB invalide.");
        }

        Directory.CreateDirectory(directory);
    }

    public List<ProjectNote> GetAll()
    {
        using var database = new LiteDatabase(_databasePath);
        var collection = database.GetCollection<ProjectNote>(CollectionName);

        return collection.FindAll()
            .OrderByDescending(note => note.CreatedAtUtc)
            .ThenBy(note => note.Id)
            .ToList();
    }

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
        var collection = database.GetCollection<ProjectNote>(CollectionName);

        collection.Insert(note);

        return note;
    }

    public bool Delete(Guid id)
    {
        if (id == Guid.Empty)
        {
            return false;
        }

        using var database = new LiteDatabase(_databasePath);
        var collection = database.GetCollection<ProjectNote>(CollectionName);

        return collection.Delete(new BsonValue(id));
    }
}