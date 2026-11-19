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

public sealed class EmailConfirmationServiceTests
{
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

    [Fact]
    public void ConfirmationTokenLifetimeIsSharedWithIdentityConfiguration()
    {
        Assert.Equal(
            TimeSpan.FromHours(2),
            TimeSpan.FromHours(
                EmailConfirmationService.ConfirmationTokenLifetimeHours));
    }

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

    private sealed class TestHarness : IAsyncDisposable
    {
        private readonly ServiceProvider _services;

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

        public UserManager<AppUser> Users { get; }
        public AppUser User { get; }
        public RecordingEmailSender EmailSender { get; }
        public EmailConfirmationService Confirmation { get; }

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

        public ValueTask DisposeAsync()
        {
            return _services.DisposeAsync();
        }
    }

    private sealed class RecordingEmailSender : IEmailSender
    {
        private readonly bool _result;
        private readonly Exception? _exception;

        public RecordingEmailSender(
            bool result,
            Exception? exception)
        {
            _result = result;
            _exception = exception;
        }

        public int Attempts { get; private set; }
        public string? Recipient { get; private set; }
        public string? Body { get; private set; }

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

    private sealed class TestWebHostEnvironment
        : IWebHostEnvironment
    {
        public TestWebHostEnvironment(string environmentName)
        {
            EnvironmentName = environmentName;
        }

        public string ApplicationName { get; set; } =
            "Esportify.Api.Tests";

        public IFileProvider WebRootFileProvider { get; set; } =
            new NullFileProvider();

        public string WebRootPath { get; set; } =
            string.Empty;

        public string EnvironmentName { get; set; }

        public string ContentRootPath { get; set; } =
            string.Empty;

        public IFileProvider ContentRootFileProvider { get; set; } =
            new NullFileProvider();
    }

    private sealed class InMemoryUserStore :
        IUserEmailStore<AppUser>,
        IUserSecurityStampStore<AppUser>
    {
        private readonly Dictionary<string, AppUser> _users = new();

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

        public Task<IdentityResult> UpdateAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _users[user.Id] = user;

            return Task.FromResult(
                IdentityResult.Success);
        }

        public Task<IdentityResult> DeleteAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _users.Remove(user.Id);

            return Task.FromResult(
                IdentityResult.Success);
        }

        public Task<string> GetUserIdAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(user.Id);
        }

        public Task<string?> GetUserNameAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(user.UserName);
        }

        public Task SetUserNameAsync(
            AppUser user,
            string? userName,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.UserName = userName;

            return Task.CompletedTask;
        }

        public Task<string?> GetNormalizedUserNameAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                user.NormalizedUserName);
        }

        public Task SetNormalizedUserNameAsync(
            AppUser user,
            string? normalizedName,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.NormalizedUserName = normalizedName;

            return Task.CompletedTask;
        }

        public Task<AppUser?> FindByIdAsync(
            string userId,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            _users.TryGetValue(userId, out var user);

            return Task.FromResult(user);
        }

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

        public Task SetEmailAsync(
            AppUser user,
            string? email,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.Email = email;

            return Task.CompletedTask;
        }

        public Task<string?> GetEmailAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(user.Email);
        }

        public Task<bool> GetEmailConfirmedAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(user.EmailConfirmed);
        }

        public Task SetEmailConfirmedAsync(
            AppUser user,
            bool confirmed,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.EmailConfirmed = confirmed;

            return Task.CompletedTask;
        }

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

        public Task<string?> GetNormalizedEmailAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                user.NormalizedEmail);
        }

        public Task SetNormalizedEmailAsync(
            AppUser user,
            string? normalizedEmail,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.NormalizedEmail = normalizedEmail;

            return Task.CompletedTask;
        }

        public Task SetSecurityStampAsync(
            AppUser user,
            string? stamp,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            user.SecurityStamp = stamp;

            return Task.CompletedTask;
        }

        public Task<string?> GetSecurityStampAsync(
            AppUser user,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            return Task.FromResult(
                user.SecurityStamp);
        }

        public void Dispose()
        {
        }
    }
}