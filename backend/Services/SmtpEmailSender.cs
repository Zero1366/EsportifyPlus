using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Esportify.Api.Services;

public sealed class SmtpEmailSender : IEmailSender
{
    private readonly EmailSmtpOptions _options;

    public SmtpEmailSender(IOptions<EmailSmtpOptions> options)
    {
        _options = options.Value;
    }

    public async Task<bool> SendAsync(
        string recipient,
        string subject,
        string textBody,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_options.Host) ||
            string.IsNullOrWhiteSpace(_options.FromAddress))
        {
            return false;
        }

        if (_options.Port is < 1 or > 65535)
        {
            throw new InvalidOperationException(
                "Le port SMTP configuré est invalide.");
        }

        var userName = string.IsNullOrWhiteSpace(_options.UserName)
            ? null
            : _options.UserName;

        var password = string.IsNullOrWhiteSpace(_options.Password)
            ? null
            : _options.Password;

        var hasUserName = userName is not null;
        var hasPassword = password is not null;

        if (hasUserName != hasPassword)
        {
            throw new InvalidOperationException(
                "Les deux paramètres d'authentification SMTP sont requis.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var message = new MimeMessage();

        message.From.Add(new MailboxAddress(
            _options.FromName,
            _options.FromAddress));

        message.To.Add(MailboxAddress.Parse(recipient));
        message.Subject = subject;
        message.Body = new TextPart("plain")
        {
            Text = textBody
        };

        using var client = new MailKit.Net.Smtp.SmtpClient();

        var socketOptions = _options.UseSsl
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.StartTls;

        await client.ConnectAsync(
            _options.Host,
            _options.Port,
            socketOptions,
            cancellationToken);

        if (userName is not null && password is not null)
        {
            await client.AuthenticateAsync(
                userName,
                password,
                cancellationToken);
        }

        await client.SendAsync(
            message,
            cancellationToken);

        await client.DisconnectAsync(
            true,
            cancellationToken);

        return true;
    }
}