using System.Collections.Concurrent;
using Esportify.Api.Services;

namespace Esportify.Api.Tests;

/// <summary>Type d’enregistrement CapturedTestEmail.</summary>
/// <param name="Recipient">Paramètre Recipient de type string.</param>
/// <param name="Subject">Paramètre Subject de type string.</param>
/// <param name="Body">Paramètre Body de type string.</param>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
internal sealed record CapturedTestEmail(
    string Recipient,
    string Subject,
    string Body);

/// <summary>Classe de tests ou de support des tests : TestEmailSender.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IEmailSender.</remarks>
internal sealed class TestEmailSender : IEmailSender
{
    /// <summary>Champ _messages de type ConcurrentQueue&lt;CapturedTestEmail&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly ConcurrentQueue<CapturedTestEmail> _messages = new();

    /// <summary>Propriété Messages de type IReadOnlyCollection&lt;CapturedTestEmail&gt;.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : expression.</remarks>
    public IReadOnlyCollection<CapturedTestEmail> Messages =>
        _messages.ToArray();

    /// <summary>Opération : SendAsync (TestEmailSender).</summary>
    /// <param name="recipient">Paramètre recipient de type string.</param>
    /// <param name="subject">Paramètre subject de type string.</param>
    /// <param name="textBody">Paramètre textBody de type string.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, Enqueue, FromResult.</remarks>
    public Task<bool> SendAsync(
        string recipient,
        string subject,
        string textBody,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _messages.Enqueue(new CapturedTestEmail(
            recipient,
            subject,
            textBody));
        return Task.FromResult(true);
    }
}