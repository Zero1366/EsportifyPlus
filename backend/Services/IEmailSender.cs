namespace Esportify.Api.Services;

/// <summary>Définit le contrat d’envoi de courriel.</summary>
public interface IEmailSender
{
    /// <summary>Contrat asynchrone d’envoi de courriel.</summary>
    /// <param name="recipient">Paramètre recipient de type string.</param>
    /// <param name="subject">Paramètre subject de type string.</param>
    /// <param name="textBody">Paramètre textBody de type string.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    Task<bool> SendAsync(
        string recipient,
        string subject,
        string textBody,
        CancellationToken cancellationToken = default);
}