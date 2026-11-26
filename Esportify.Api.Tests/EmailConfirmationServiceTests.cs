using System.Text;
using Esportify.Api.Models;
using Esportify.Api.Pages;
using Esportify.Api.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Esportify.Api.Tests;

/// <summary>Classe de tests ou de support des tests : EmailConfirmationServiceTests.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public sealed class EmailConfirmationServiceTests
{
    /// <summary>Scénario de test : SendAsyncBuildsEncodedLinkAndPageConfirmsUser.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateAsync, SendAsync, Equal, NotNull, False, IsNullOrWhiteSpace, GetConfirmationUri, ParseQuery, ToString, DoesNotContain, OnPostConfirmAsync, IsType, True, Contains. Statuts référencés : ConfirmationEmailStatus.Sent.</remarks>
    [Fact]
    public async Task SendAsyncBuildsEncodedLinkAndPageConfirmsUser()
    {
        await using var harness = await TestHarness.CreateAsync(
            "https://esportify.example/app/",
            "Production");

        var status = await harness.Confirmation.SendAsync(
            harness.User);

        Assert.Equal(
            ConfirmationEmailStatus.Sent,
            status);

        Assert.Equal(1, harness.EmailSender.Attempts);
        Assert.Equal(
            harness.User.Email,
            harness.EmailSender.Recipient);

        Assert.NotNull(harness.EmailSender.Body);
        // Le libelle du message peut evoluer sans changer la securite.
        // La duree du jeton et sa validation sont testees ci-dessous
        // et dans ConfirmationTokenLifetimeIsSharedWithIdentityConfiguration.
        Assert.False(string.IsNullOrWhiteSpace(harness.EmailSender.Body));

        var confirmationUri = GetConfirmationUri(
            harness.EmailSender.Body);

        Assert.Equal("https", confirmationUri.Scheme);
        Assert.Equal(
            "/app/ConfirmerEmail",
            confirmationUri.AbsolutePath);

        var query = QueryHelpers.ParseQuery(
            confirmationUri.Query);

        Assert.Equal(
            harness.User.Id,
            query["userId"].ToString());

        var code = query["code"].ToString();

        Assert.DoesNotContain("=", code);
        Assert.DoesNotContain("+", code);
        Assert.DoesNotContain("/", code);

        var page = new ConfirmerEmailModel(
            harness.Users)
        {
            UserId = harness.User.Id,
            Code = code
        };

        var result = await page.OnPostConfirmAsync();

        Assert.IsType<PageResult>(result);
        Assert.True(harness.User.EmailConfirmed);

        Assert.Contains(
            "confirmée",
            page.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Scénario de test : SendAsyncRejectsInvalidOrCredentialBearingPublicUrl.</summary>
    /// <param name="baseUrl">Paramètre baseUrl de type string.</param>
    /// <param name="environment">Paramètre environment de type string.</param>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Theory ; InlineData. Appels observés dans la syntaxe : CreateAsync, SendAsync, Equal, False. Statuts référencés : ConfirmationEmailStatus.NotConfigured.</remarks>
    [Theory]
    [InlineData("http://esportify.example/app", "Production")]
    [InlineData("https://esportify.example/app?source=test", "Production")]
    [InlineData("https://esportify.example/app#section", "Production")]
    [InlineData("https://jury:placeholder@esportify.example/app", "Production")]
    [InlineData("not-a-url", "Production")]
    public async Task SendAsyncRejectsInvalidOrCredentialBearingPublicUrl(
        string baseUrl,
        string environment)
    {
        await using var harness = await TestHarness.CreateAsync(
            baseUrl,
            environment);

        var status = await harness.Confirmation.SendAsync(
            harness.User);

        Assert.Equal(
            ConfirmationEmailStatus.NotConfigured,
            status);

        Assert.Equal(0, harness.EmailSender.Attempts);
        Assert.False(harness.User.EmailConfirmed);
    }

    /// <summary>Scénario de test : SendAsyncAllowsHttpOnlyForLocalDevelopment.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateAsync, SendAsync, Equal, NotNull, GetConfirmationUri. Statuts référencés : ConfirmationEmailStatus.Sent.</remarks>
    [Fact]
    public async Task SendAsyncAllowsHttpOnlyForLocalDevelopment()
    {
        await using var harness = await TestHarness.CreateAsync(
            "http://localhost:5000/app",
            "Development");

        var status = await harness.Confirmation.SendAsync(
            harness.User);

        Assert.Equal(
            ConfirmationEmailStatus.Sent,
            status);

        Assert.NotNull(harness.EmailSender.Body);

        var confirmationUri = GetConfirmationUri(
            harness.EmailSender.Body);

        Assert.Equal(
            "/app/ConfirmerEmail",
            confirmationUri.AbsolutePath);
    }

    /// <summary>Scénario de test : SendAsyncReturnsNotConfiguredWhenSenderReturnsFalse.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateAsync, SendAsync, Equal, False. Statuts référencés : ConfirmationEmailStatus.NotConfigured.</remarks>
    [Fact]
    public async Task SendAsyncReturnsNotConfiguredWhenSenderReturnsFalse()
    {
        await using var harness = await TestHarness.CreateAsync(
            "https://esportify.example",
            "Production",
            sendResult: false);

        var status = await harness.Confirmation.SendAsync(
            harness.User);

        Assert.Equal(
            ConfirmationEmailStatus.NotConfigured,
            status);

        Assert.Equal(1, harness.EmailSender.Attempts);
        Assert.False(harness.User.EmailConfirmed);
    }

    /// <summary>Scénario de test : SendAsyncReturnsFailedWhenSenderThrows.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateAsync, SendAsync, Equal, False. Statuts référencés : ConfirmationEmailStatus.Failed.</remarks>
    [Fact]
    public async Task SendAsyncReturnsFailedWhenSenderThrows()
    {
        await using var harness = await TestHarness.CreateAsync(
            "https://esportify.example",
            "Production",
            sendException: new InvalidOperationException(
                "synthetic SMTP failure"));

        var status = await harness.Confirmation.SendAsync(
            harness.User);

        Assert.Equal(
            ConfirmationEmailStatus.Failed,
            status);

        Assert.Equal(1, harness.EmailSender.Attempts);
        Assert.False(harness.User.EmailConfirmed);
    }

    /// <summary>Scénario de test : ConfirmationTokenExpiresAndCannotConfirmUser.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateAsync, FromDays, SendAsync, Equal, NotNull, GetConfirmationUri, ParseQuery, ToString, OnPostConfirmAsync, False, Contains. Statuts référencés : ConfirmationEmailStatus.Sent.</remarks>
    [Fact]
    public async Task ConfirmationTokenExpiresAndCannotConfirmUser()
    {
        await using var harness = await TestHarness.CreateAsync(
            "https://esportify.example",
            "Production",
            tokenLifespan: TimeSpan.FromDays(-1));

        var status = await harness.Confirmation.SendAsync(
            harness.User);

        Assert.Equal(
            ConfirmationEmailStatus.Sent,
            status);

        Assert.NotNull(harness.EmailSender.Body);

        var confirmationUri = GetConfirmationUri(
            harness.EmailSender.Body);

        var query = QueryHelpers.ParseQuery(
            confirmationUri.Query);

        var page = new ConfirmerEmailModel(
            harness.Users)
        {
            UserId = harness.User.Id,
            Code = query["code"].ToString()
        };

        await page.OnPostConfirmAsync();

        Assert.False(harness.User.EmailConfirmed);

        Assert.Contains(
            "invalide ou expiré",
            page.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Scénario de test : ConfirmationPageRejectsMalformedAndInvalidTokens.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : CreateAsync, OnPostConfirmAsync, False, Contains, Base64UrlEncode, GetBytes.</remarks>
    [Fact]
    public async Task ConfirmationPageRejectsMalformedAndInvalidTokens()
    {
        await using var harness = await TestHarness.CreateAsync(
            "https://esportify.example",
            "Production");

        var malformedPage = new ConfirmerEmailModel(
            harness.Users)
        {
            UserId = harness.User.Id,
            Code = "%%%"
        };

        await malformedPage.OnPostConfirmAsync();

        Assert.False(harness.User.EmailConfirmed);

        Assert.Contains(
            "invalide ou expiré",
            malformedPage.Message,
            StringComparison.OrdinalIgnoreCase);

        var invalidTokenPage = new ConfirmerEmailModel(
            harness.Users)
        {
            UserId = harness.User.Id,
            Code = WebEncoders.Base64UrlEncode(
                Encoding.UTF8.GetBytes(
                    "not-an-identity-token"))
        };

        await invalidTokenPage.OnPostConfirmAsync();

        Assert.False(harness.User.EmailConfirmed);

        Assert.Contains(
            "invalide ou expiré",
            invalidTokenPage.Message,
            StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Scénario de test : ConfirmationTokenLifetimeIsSharedWithIdentityConfiguration.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Attributs déclarés : Fact. Appels observés dans la syntaxe : Equal, FromHours.</remarks>
    [Fact]
    public void ConfirmationTokenLifetimeIsSharedWithIdentityConfiguration()
    {
        Assert.Equal(
            TimeSpan.FromHours(2),
            TimeSpan.FromHours(
                EmailConfirmationService.ConfirmationTokenLifetimeHours));
    }

    /// <summary>Consultation : GetConfirmationUri (EmailConfirmationServiceTests).</summary>
    /// <param name="body">Paramètre body de type string.</param>
    /// <returns>Résultat de type Uri.</returns>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : First, Select, Split, Trim, TryCreate.</remarks>
    private static Uri GetConfirmationUri(string body)
    {
        var line = body.Split(
                '\n',
                StringSplitOptions.RemoveEmptyEntries)
            .Select(value => value.Trim())
            .First(value =>
                Uri.TryCreate(
                    value,
                    UriKind.Absolute,
                    out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttps ||
                 uri.Scheme == Uri.UriSchemeHttp));

        return new Uri(line, UriKind.Absolute);
    }

    /// <summary>Classe de tests ou de support des tests : TestHarness.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IAsyncDisposable.</remarks>
    private sealed class TestHarness : IAsyncDisposable
    {
        /// <summary>Champ _services de type ServiceProvider.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        private readonly ServiceProvider _services;

        /// <summary>Initialise une instance de TestHarness avec les dépendances indiquées par la signature.</summary>
        /// <param name="services">Paramètre services de type ServiceProvider.</param>
        /// <param name="users">Paramètre users de type UserManager&lt;AppUser&gt;.</param>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="emailSender">Paramètre emailSender de type RecordingEmailSender.</param>
        /// <param name="confirmation">Paramètre confirmation de type EmailConfirmationService.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        private TestHarness(
            ServiceProvider services,
            UserManager<AppUser> users,
            AppUser user,
            RecordingEmailSender emailSender,
            EmailConfirmationService confirmation)
        {
            _services = services;
            Users = users;
            User = user;
            EmailSender = emailSender;
            Confirmation = confirmation;
        }

        /// <summary>Propriété Users de type UserManager&lt;AppUser&gt;.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get.</remarks>
        public UserManager<AppUser> Users { get; }
        /// <summary>Propriété User de type AppUser.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get.</remarks>
        public AppUser User { get; }
        /// <summary>Propriété EmailSender de type RecordingEmailSender.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get.</remarks>
        public RecordingEmailSender EmailSender { get; }
        /// <summary>Propriété Confirmation de type EmailConfirmationService.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get.</remarks>
        public EmailConfirmationService Confirmation { get; }

        /// <summary>Création : CreateAsync (EmailConfirmationServiceTests.TestHarness).</summary>
        /// <param name="publicBaseUrl">Paramètre publicBaseUrl de type string?.</param>
        /// <param name="environment">Paramètre environment de type string.</param>
        /// <param name="tokenLifespan">Paramètre tokenLifespan de type TimeSpan?.</param>
        /// <param name="sendResult">Paramètre sendResult de type bool.</param>
        /// <param name="sendException">Paramètre sendException de type Exception?.</param>
        /// <returns>Résultat de type Task&lt;TestHarness&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : AddLogging, UseEphemeralDataProtectionProvider, AddDataProtection, Configure, FromHours, AddDefaultTokenProviders, AddIdentityCore, AddSingleton, BuildServiceProvider, GetRequiredService, CreateAsync, True, Build, AddInMemoryCollection.</remarks>
        public static async Task<TestHarness> CreateAsync(
            string? publicBaseUrl,
            string environment,
            TimeSpan? tokenLifespan = null,
            bool sendResult = true,
            Exception? sendException = null)
        {
            var services = new ServiceCollection();

            services.AddLogging();

            services.AddDataProtection()
                .UseEphemeralDataProtectionProvider();

            services.Configure<DataProtectionTokenProviderOptions>(
                options =>
                {
                    options.TokenLifespan =
                        tokenLifespan ??
                        TimeSpan.FromHours(
                            EmailConfirmationService
                                .ConfirmationTokenLifetimeHours);
                });

            services.AddIdentityCore<AppUser>()
                .AddDefaultTokenProviders();

            services.AddSingleton<IUserStore<AppUser>,
                InMemoryUserStore>();

            var provider = services.BuildServiceProvider();

            var users = provider.GetRequiredService<
                UserManager<AppUser>>();

            var user = new AppUser
            {
                UserName = "player@example.test",
                Email = "player@example.test",
                NormalizedUserName =
                    "PLAYER@EXAMPLE.TEST",
                NormalizedEmail =
                    "PLAYER@EXAMPLE.TEST",
                DisplayName = "Test Player",
                EmailConfirmed = false
            };

            var createResult = await users.CreateAsync(user);

            Assert.True(createResult.Succeeded);

            var emailSender = new RecordingEmailSender(
                sendResult,
                sendException);

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["Email:PublicBaseUrl"] =
                            publicBaseUrl
                    })
                .Build();

            var hostEnvironment =
                new TestWebHostEnvironment(environment);

            var confirmation = new EmailConfirmationService(
                users,
                emailSender,
                configuration,
                hostEnvironment,
                NullLogger<EmailConfirmationService>.Instance);

            return new TestHarness(
                provider,
                users,
                user,
                emailSender,
                confirmation);
        }

        /// <summary>Opération : DisposeAsync (EmailConfirmationServiceTests.TestHarness).</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : DisposeAsync.</remarks>
        public ValueTask DisposeAsync()
        {
            return _services.DisposeAsync();
        }
    }

    /// <summary>Classe de tests ou de support des tests : RecordingEmailSender.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IEmailSender.</remarks>
    private sealed class RecordingEmailSender : IEmailSender
    {
        /// <summary>Champ _result de type bool.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        private readonly bool _result;
        /// <summary>Champ _exception de type Exception?.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        private readonly Exception? _exception;

        /// <summary>Initialise une instance de RecordingEmailSender avec les dépendances indiquées par la signature.</summary>
        /// <param name="result">Paramètre result de type bool.</param>
        /// <param name="exception">Paramètre exception de type Exception?.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        public RecordingEmailSender(
            bool result,
            Exception? exception)
        {
            _result = result;
            _exception = exception;
        }

        /// <summary>Propriété Attempts de type int.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
        public int Attempts { get; private set; }
        /// <summary>Propriété Recipient de type string?.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
        public string? Recipient { get; private set; }
        /// <summary>Propriété Body de type string?.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
        public string? Body { get; private set; }

        /// <summary>Opération : SendAsync (EmailConfirmationServiceTests.RecordingEmailSender).</summary>
        /// <param name="recipient">Paramètre recipient de type string.</param>
        /// <param name="subject">Paramètre subject de type string.</param>
        /// <param name="textBody">Paramètre textBody de type string.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat booléen du contrôle.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, FromException, FromResult.</remarks>
        public Task<bool> SendAsync(
            string recipient,
            string subject,
            string textBody,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();

            Attempts++;
            Recipient = recipient;
            Body = textBody;

            if (_exception is not null)
            {
                return Task.FromException<bool>(_exception);
            }

            return Task.FromResult(_result);
        }
    }

    /// <summary>Classe de tests ou de support des tests : TestWebHostEnvironment.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IWebHostEnvironment.</remarks>
    private sealed class TestWebHostEnvironment
        : IWebHostEnvironment
    {
        /// <summary>Initialise une instance de TestWebHostEnvironment avec les dépendances indiquées par la signature.</summary>
        /// <param name="environmentName">Paramètre environmentName de type string.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        public TestWebHostEnvironment(string environmentName)
        {
            EnvironmentName = environmentName;
        }

        /// <summary>Propriété ApplicationName de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
        public string ApplicationName { get; set; } =
            "Esportify.Api.Tests";

        /// <summary>Propriété WebRootFileProvider de type IFileProvider.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
        public IFileProvider WebRootFileProvider { get; set; } =
            new NullFileProvider();

        /// <summary>Propriété WebRootPath de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
        public string WebRootPath { get; set; } =
            string.Empty;

        /// <summary>Propriété EnvironmentName de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
        public string EnvironmentName { get; set; }

        /// <summary>Propriété ContentRootPath de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
        public string ContentRootPath { get; set; } =
            string.Empty;

        /// <summary>Propriété ContentRootFileProvider de type IFileProvider.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Accesseurs déclarés : get, set.</remarks>
        public IFileProvider ContentRootFileProvider { get; set; } =
            new NullFileProvider();
    }

    /// <summary>Classe de tests ou de support des tests : InMemoryUserStore.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Types de base ou interfaces : IUserEmailStore&lt;AppUser&gt;, IUserSecurityStampStore&lt;AppUser&gt;.</remarks>
    private sealed class InMemoryUserStore :
        IUserEmailStore<AppUser>,
        IUserSecurityStampStore<AppUser>
    {
        /// <summary>Champ _users de type Dictionary&lt;string, AppUser&gt;.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        private readonly Dictionary<string, AppUser> _users = new();

        /// <summary>Création : CreateAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat de type Task&lt;IdentityResult&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, IsNullOrWhiteSpace, ToString, NewGuid, FromResult.</remarks>
        public Task<IdentityResult> CreateAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.Id = string.IsNullOrWhiteSpace(user.Id)
                ? Guid.NewGuid().ToString("N")
                : user.Id;

            if (string.IsNullOrWhiteSpace(user.SecurityStamp))
            {
                user.SecurityStamp =
                    Guid.NewGuid().ToString("N");
            }

            _users[user.Id] = user;

            return Task.FromResult(
                IdentityResult.Success);
        }

        /// <summary>Modification : UpdateAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat de type Task&lt;IdentityResult&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, FromResult.</remarks>
        public Task<IdentityResult> UpdateAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _users[user.Id] = user;

            return Task.FromResult(
                IdentityResult.Success);
        }

        /// <summary>Suppression : DeleteAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat de type Task&lt;IdentityResult&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, Remove, FromResult.</remarks>
        public Task<IdentityResult> DeleteAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _users.Remove(user.Id);

            return Task.FromResult(
                IdentityResult.Success);
        }

        /// <summary>Consultation : GetUserIdAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat de type Task&lt;string&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, FromResult.</remarks>
        public Task<string> GetUserIdAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(user.Id);
        }

        /// <summary>Consultation : GetUserNameAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat de type Task&lt;string?&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, FromResult.</remarks>
        public Task<string?> GetUserNameAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(user.UserName);
        }

        /// <summary>Opération : SetUserNameAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="userName">Paramètre userName de type string?.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested.</remarks>
        public Task SetUserNameAsync(
            AppUser user,
            string? userName,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.UserName = userName;

            return Task.CompletedTask;
        }

        /// <summary>Consultation : GetNormalizedUserNameAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat de type Task&lt;string?&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, FromResult.</remarks>
        public Task<string?> GetNormalizedUserNameAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                user.NormalizedUserName);
        }

        /// <summary>Opération : SetNormalizedUserNameAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="normalizedName">Paramètre normalizedName de type string?.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested.</remarks>
        public Task SetNormalizedUserNameAsync(
            AppUser user,
            string? normalizedName,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.NormalizedUserName = normalizedName;

            return Task.CompletedTask;
        }

        /// <summary>Recherche : FindByIdAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="userId">Identifiant du compte utilisateur.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat de type Task&lt;AppUser?&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, TryGetValue, FromResult.</remarks>
        public Task<AppUser?> FindByIdAsync(
            string userId,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _users.TryGetValue(userId, out var user);

            return Task.FromResult(user);
        }

        /// <summary>Recherche : FindByNameAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="normalizedUserName">Paramètre normalizedUserName de type string.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat de type Task&lt;AppUser?&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, FirstOrDefault, Equals, FromResult.</remarks>
        public Task<AppUser?> FindByNameAsync(
            string normalizedUserName,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var user = _users.Values.FirstOrDefault(
                item => string.Equals(
                    item.NormalizedUserName,
                    normalizedUserName,
                    StringComparison.Ordinal));

            return Task.FromResult(user);
        }

        /// <summary>Opération : SetEmailAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="email">Paramètre email de type string?.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested.</remarks>
        public Task SetEmailAsync(
            AppUser user,
            string? email,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.Email = email;

            return Task.CompletedTask;
        }

        /// <summary>Consultation : GetEmailAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat de type Task&lt;string?&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, FromResult.</remarks>
        public Task<string?> GetEmailAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(user.Email);
        }

        /// <summary>Consultation : GetEmailConfirmedAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat booléen du contrôle.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, FromResult.</remarks>
        public Task<bool> GetEmailConfirmedAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(user.EmailConfirmed);
        }

        /// <summary>Opération : SetEmailConfirmedAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="confirmed">Paramètre confirmed de type bool.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested.</remarks>
        public Task SetEmailConfirmedAsync(
            AppUser user,
            bool confirmed,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.EmailConfirmed = confirmed;

            return Task.CompletedTask;
        }

        /// <summary>Recherche : FindByEmailAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="normalizedEmail">Paramètre normalizedEmail de type string.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat de type Task&lt;AppUser?&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, FirstOrDefault, Equals, FromResult.</remarks>
        public Task<AppUser?> FindByEmailAsync(
            string normalizedEmail,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var user = _users.Values.FirstOrDefault(
                item => string.Equals(
                    item.NormalizedEmail,
                    normalizedEmail,
                    StringComparison.Ordinal));

            return Task.FromResult(user);
        }

        /// <summary>Consultation : GetNormalizedEmailAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat de type Task&lt;string?&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, FromResult.</remarks>
        public Task<string?> GetNormalizedEmailAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                user.NormalizedEmail);
        }

        /// <summary>Opération : SetNormalizedEmailAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="normalizedEmail">Paramètre normalizedEmail de type string?.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested.</remarks>
        public Task SetNormalizedEmailAsync(
            AppUser user,
            string? normalizedEmail,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.NormalizedEmail = normalizedEmail;

            return Task.CompletedTask;
        }

        /// <summary>Opération : SetSecurityStampAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="stamp">Paramètre stamp de type string?.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested.</remarks>
        public Task SetSecurityStampAsync(
            AppUser user,
            string? stamp,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.SecurityStamp = stamp;

            return Task.CompletedTask;
        }

        /// <summary>Consultation : GetSecurityStampAsync (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <param name="user">Paramètre user de type AppUser.</param>
        /// <param name="cancellationToken">Jeton d’annulation transmis à l’opération.</param>
        /// <returns>Résultat de type Task&lt;string?&gt;.</returns>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider. Appels observés dans la syntaxe : ThrowIfCancellationRequested, FromResult.</remarks>
        public Task<string?> GetSecurityStampAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                user.SecurityStamp);
        }

        /// <summary>Opération : Dispose (EmailConfirmationServiceTests.InMemoryUserStore).</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        public void Dispose()
        {
        }
    }
}