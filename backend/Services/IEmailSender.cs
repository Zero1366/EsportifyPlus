namespace Esportify.Api.Services;

public interface IEmailSender
{
    Task<bool> SendAsync(
        string recipient,
        string subject,
        string textBody,
        CancellationToken cancellationToken = default);
}