using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

/// <summary>
/// Options propres aux jetons de confirmation e-mail.
/// </summary>
public sealed class EsportifyEmailConfirmationTokenOptions
    : DataProtectionTokenProviderOptions
{
}

/// <summary>
/// Fournisseur de confirmation e-mail independant
/// du fournisseur de reinitialisation du mot de passe.
/// </summary>
public sealed class EsportifyEmailConfirmationTokenProvider<TUser>
    : DataProtectorTokenProvider<TUser>
    where TUser : class
{
    public EsportifyEmailConfirmationTokenProvider(
        IDataProtectionProvider dataProtectionProvider,
        IOptions<EsportifyEmailConfirmationTokenOptions> options,
        ILogger<DataProtectorTokenProvider<TUser>> logger)
        : base(dataProtectionProvider, options, logger)
    {
    }
}
