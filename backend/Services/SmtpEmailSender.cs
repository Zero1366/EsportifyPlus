using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Esportify.Api.Services;

/// <summary>Implémente l’envoi de courriel par SMTP avec MailKit.</summary>
/// <remarks>Types de base ou interfaces : IEmailSender.</remarks>
public sealed class SmtpEmailSender : IEmailSender
{
    /// <summary>Champ _options de type EmailSmtpOptions.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    private readonly EmailSmtpOptions _options;

    /// <summary>Initialise une instance de SmtpEmailSender avec les dépendances indiquées par la signature.</summary>
    /// <param name="options">Paramètre options de type IOptions&lt;EmailSmtpOptions&gt;.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    public SmtpEmailSender(IOptions<EmailSmtpOptions> options)
    {
        _options = options.Value;
    }

    /// <summary>Opération : SendAsync (SmtpEmailSender).</summary>
    /// <param name="recipient">Paramètre recipient de type string.</param>
    /// <param name="subject">Paramètre subject de type string.</param>
    /// <param name="textBody">Paramètre textBody de type string.</param>
    /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
    /// <returns>Résultat booléen du contrôle.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : IsNullOrWhiteSpace, ThrowIfCancellationRequested, Add, Parse, ConnectAsync, AuthenticateAsync, SendAsync, DisconnectAsync.</remarks>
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
        var body = new BodyBuilder
        {
            TextBody = textBody,
            HtmlBody = BuildHtmlBody(subject, textBody)
        };



        message.Body = body.ToMessageBody();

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

    // Construction HTML avec encodage des donnees dynamiques.
    private static string BuildLegacyHtmlBody(
        string subject,
        string textBody)
    {
        var safeSubject =
            System.Net.WebUtility.HtmlEncode(subject);

        var safeBody =
            System.Net.WebUtility.HtmlEncode(textBody)
                .Replace("\r\n", "\n")
                .Replace("\n", "<br>");

        return $"""
            <!DOCTYPE html>
            <html lang="fr">
            <head>
                <meta charset="utf-8">
                <meta name="viewport"
                      content="width=device-width, initial-scale=1">
                <title>{safeSubject}</title>
            </head>
            <body style="margin:0;background:#171125;
                         font-family:Arial,sans-serif;">
                <table role="presentation" width="100%"
                       cellpadding="0" cellspacing="0">
                    <tr>
                        <td align="center" style="padding:24px;">
                            <table role="presentation"
                                   width="100%"
                                   style="max-width:600px;
                                          background:#30223F;
                                          color:#FFF6EA;">
                                <tr>
                                    <td style="background:#FF921E;
                                               color:#171125;
                                               padding:24px;
                                               font-size:28px;
                                               font-weight:bold;">
                                        Esportify+
                                    </td>
                                </tr>
                                <tr>
                                    <td style="padding:24px;
                                               line-height:1.7;
                                               overflow-wrap:anywhere;
                                               word-break:break-word;">
                                        <h2 style="color:#FF921E;">
                                            {safeSubject}
                                        </h2>
                                        <p>{safeBody}</p>
                                    </td>
                                </tr>
                                <tr>
                                    <td style="padding:20px;
                                               font-size:12px;
                                               color:#FFF6EA;">
                                        Esportify+ — Message automatique.
                                        Ne communiquez jamais vos
                                        identifiants.
                                    </td>
                                </tr>
                            </table>
                        </td>
                    </tr>
                </table>
            </body>
            </html>
            """;
    }


    /// <summary>
    /// Construit le courriel HTML transactionnel Esportify+.
    /// </summary>
    private static string BuildHtmlBody(
        string subject,
        string textBody)
    {
        var encode = new Func<string, string>(
            System.Net.WebUtility.HtmlEncode);

        var lines = textBody
            .Replace("\r\n", "\n")
            .Split('\n');

        Uri? actionUri = null;
        string? actionLine = null;

        foreach (var line in lines)
        {
            if (Uri.TryCreate(
                    line.Trim(),
                    UriKind.Absolute,
                    out var candidate)
                && candidate.Scheme == Uri.UriSchemeHttps
                && (candidate.AbsolutePath.Equals(
                        "/ConfirmerEmail",
                        StringComparison.OrdinalIgnoreCase)
                    || candidate.AbsolutePath.Equals(
                        "/ReinitialiserMotDePasse",
                        StringComparison.OrdinalIgnoreCase)))
            {
                actionUri = candidate;
                actionLine = line;
                break;
            }
        }

        if (actionUri is null)
        {
            return BuildLegacyHtmlBody(subject, textBody);
        }

        var isConfirmation = actionUri.AbsolutePath.Equals(
            "/ConfirmerEmail",
            StringComparison.OrdinalIgnoreCase);

        var title = isConfirmation
            ? "Confirmez votre adresse e-mail"
            : "Réinitialisez votre mot de passe";

        var description = isConfirmation
            ? "Pour confirmer votre adresse e-mail Esportify+, cliquez sur le bouton ci-dessous."
            : "Pour choisir un nouveau mot de passe, cliquez sur le bouton ci-dessous.";

        var button = isConfirmation
            ? "Confirmer mon adresse e-mail"
            : "Réinitialiser mon mot de passe";

        var url = encode(actionLine!.Trim());


        return $$"""
<!DOCTYPE html>
<html lang="fr">
<head>
<meta charset="UTF-8">
<meta name="viewport"
content="width=device-width,initial-scale=1.0">
<meta name="color-scheme" content="light">
<meta name="supported-color-schemes" content="light">
<title>Esportify+</title>

<style>
:root {
    color-scheme:light;
    supported-color-schemes:light;
}

table {
    border-spacing:0;
    mso-table-lspace:0pt;
    mso-table-rspace:0pt;
}

@media only screen and (max-width:480px) {
    .email-header {
        padding:20px 14px !important;
    }

    .email-brand {
        font-size:28px !important;
    }

    .email-content {
        padding:26px 18px !important;
    }

    .email-title {
        font-size:24px !important;
        line-height:1.35 !important;
    }

    .email-description {
        font-size:16px !important;
    }

    .email-button {
        font-size:16px !important;
        padding:15px 10px !important;
    }

    .email-footer {
        padding:18px 14px !important;
    }
}
</style>
</head>

<body style="
margin:0;
padding:0;
background-color:transparent;
font-family:Arial,Helvetica,sans-serif;
-webkit-text-size-adjust:100%;
-ms-text-size-adjust:100%;">

<table role="presentation"
width="100%"
cellspacing="0"
cellpadding="0"
border="0"
style="width:100%;">

<tr>
<td align="center"
style="padding:12px 6px;">

<!--[if mso]>
<table role="presentation"
width="560"
align="center"
cellspacing="0"
cellpadding="0"
border="0">
<tr><td>
<![endif]-->

<table role="presentation"
width="100%"
cellspacing="0"
cellpadding="0"
border="0"
bgcolor="#171125"
style="
width:100%;
max-width:560px;
table-layout:fixed;
background-color:#171125;
border-radius:12px;">

<!-- IDENTITE VISUELLE -->

<tr>
<td class="email-header"
align="center"
bgcolor="#171125"
style="
padding:26px 20px;
background-color:#171125;
border-radius:12px 12px 0 0;">

<p class="email-brand"
style="
margin:0;
font-size:32px;
line-height:1.25;
font-weight:bold;
letter-spacing:0.5px;
color:#FFF6EA;">
Esportify<span style="color:#FF921E;">+</span>
</p>

</td>
</tr>

<!-- SEPARATION GRAPHIQUE -->

<tr>
<td height="3"
bgcolor="#FF921E"
style="
height:3px;
font-size:0;
line-height:3px;
background-color:#FF921E;">&nbsp;</td>
</tr>

<!-- CONTENU PRINCIPAL -->

<tr>
<td class="email-content"
bgcolor="#30223F"
style="
padding:36px 28px;
background-color:#30223F;
color:#FFF6EA;
overflow-wrap:break-word;">

<h1 class="email-title"
style="
margin:0 0 20px;
font-size:28px;
line-height:1.35;
font-weight:bold;
text-align:center;
color:#FFF6EA;">
{{encode(title)}}
</h1>

<p class="email-description"
style="
margin:0 0 28px;
font-size:17px;
line-height:1.7;
text-align:center;
color:#FFF6EA;">
{{encode(description)}}
</p>

<!-- ACTION PRINCIPALE -->

<table role="presentation"
width="100%"
align="center"
cellspacing="0"
cellpadding="0"
border="0"
style="
width:100%;
max-width:340px;
table-layout:fixed;">

<tr>
<td align="center"
bgcolor="#FF921E"
style="
background-color:#FF921E;
border-radius:8px;
mso-padding-alt:16px 12px;">

<a class="email-button"
href="{{url}}"
style="
display:block;
padding:16px 12px;
font-size:17px;
line-height:24px;
font-weight:bold;
text-align:center;
text-decoration:none;
white-space:normal;
color:#171125;
background-color:#FF921E;
border-radius:8px;
mso-padding-alt:0;">
{{encode(button)}}
</a>

</td>
</tr>
</table>

<!-- LIEN ALTERNATIF -->

<p style="
margin:22px 0 28px;
font-size:14px;
line-height:1.7;
text-align:center;
color:#FFF6EA;">
Si le bouton ne fonctionne pas,
<a href="{{url}}"
style="
color:#FFB86B;
font-weight:bold;
text-decoration:underline;">
utilisez ce lien.
</a>
</p>

<!-- CONSIGNES DE SECURITE -->

<table role="presentation"
width="100%"
cellspacing="0"
cellpadding="0"
border="0">

<tr>
<td style="
border-top:1px solid #65536F;
padding-top:22px;
font-size:14px;
line-height:1.7;
color:#E5DCEB;">

<p style="
margin:0 0 12px;
font-size:14px;
line-height:1.7;
color:#E5DCEB;">
Pour votre sécurité, utilisez ce lien avant son expiration.
</p>

<p style="
margin:0;
font-size:14px;
line-height:1.7;
color:#E5DCEB;">
{{(isConfirmation
    ? "Si vous n'avez pas demandé cette inscription, vous pouvez ignorer ce message."
    : "Si vous n'avez pas demandé cette réinitialisation, vous pouvez ignorer ce message.")}}
</p>

</td>
</tr>
</table>

</td>
</tr>

<!-- PIED DE PAGE -->

<tr>
<td class="email-footer"
align="center"
bgcolor="#171125"
style="
padding:20px 16px;
background-color:#171125;
border-radius:0 0 12px 12px;
font-size:14px;
line-height:1.6;
color:#DDD2E5;">

<p style="
margin:0 0 6px;
font-size:15px;
font-weight:bold;
color:#FFF6EA;">
Esportify+
</p>

<p style="
margin:0;
font-size:14px;
line-height:1.6;
color:#DDD2E5;">
Message automatique de gestion de compte.
</p>

</td>
</tr>
</table>

<!--[if mso]>
</td></tr></table>
<![endif]-->

</td>
</tr>
</table>
</body>
</html>
""";
    }

}
