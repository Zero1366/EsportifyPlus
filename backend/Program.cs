using Microsoft.AspNetCore.Authentication;
using Esportify.Api;
using Esportify.Api.Data;
using Esportify.Api.Models;
using Esportify.Api.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);

ConfigureDatabase(builder);
ConfigureDataProtection(builder);
ConfigureIdentity(builder);
ConfigureAuthentication(builder);
ConfigureAntiforgery(builder);
ConfigureRateLimiting(builder);

// Services métier
builder.Services.AddSingleton<DeletionQuotaService>();
builder.Services.AddScoped<TournamentRegistrationService>();
builder.Services.AddScoped<FriendlyMatchRegistrationService>();
builder.Services.AddScoped<CommunityEventService>();
builder.Services.AddScoped<CommunityEventParticipationService>();
builder.Services.AddScoped<CommunityEventSimulationService>();
builder.Services.AddScoped<ProjectNotesService>();

builder.Services.Configure<EmailSmtpOptions>(
    builder.Configuration.GetSection("Email:Smtp"));

builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<EmailConfirmationService>();
builder.Services.AddScoped<AccountRegistrationService>();

builder.Services.AddScoped<TournamentSimulationService>();

// Option de création du premier administrateur
var bootstrapAdmin = args.Contains(
    "--bootstrap-admin=true",
    StringComparer.Ordinal);

// Services automatiques désactivés pendant les tests,
// les migrations et le bootstrap administrateur.
if (!builder.Environment.IsEnvironment(AppEnvironmentNames.Testing) &&
    !builder.Environment.IsEnvironment("Migration") &&
    !bootstrapAdmin)
{
    builder.Services.AddHostedService<TournamentSimulationBackgroundService>();
    builder.Services.AddHostedService<CommunityEventSimulationBackgroundService>();
}

builder.Services.AddControllersWithViews();

// Securisation du cookie temporaire MVC.
builder.Services.Configure<
    Microsoft.AspNetCore.Mvc.CookieTempDataProviderOptions>(
    options =>
    {
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });


// Associer les politiques de limitation aux pages Razor concernées.
builder.Services.AddRazorPages(options =>
{
    (string Page, string Policy)[] protectedPages =
    [
        ("/MotDePasseOublie", "password-reset-request"),
        ("/ReinitialiserMotDePasse", "password-reset-confirm"),
        ("/RenvoyerConfirmation", "resend-confirmation")
    ];

    foreach (var (page, policy) in protectedPages)
    {
        options.Conventions.AddPageApplicationModelConvention(
            page,
            model => model.EndpointMetadata.Add(
                new EnableRateLimitingAttribute(policy)));
    }
});

builder.Services.AddOpenApi();

builder.Services.AddHsts(options =>
{
    options.MaxAge = TimeSpan.FromDays(365);
    options.IncludeSubDomains = false;
    options.Preload = false;
});


// Fournisseur dedie a la confirmation d'adresse e-mail.
builder.Services.Configure<IdentityOptions>(options =>
{
    options.Tokens.EmailConfirmationTokenProvider =
        "EsportifyEmailConfirmation";

    options.Tokens.PasswordResetTokenProvider =
        TokenOptions.DefaultProvider;
});

builder.Services.Configure<
    EsportifyEmailConfirmationTokenOptions>(options =>
{
    options.Name = "EsportifyEmailConfirmation";
    options.TokenLifespan = TimeSpan.FromHours(1);
});

var app = builder.Build();

// Prise en charge du proxy inverse HTTPS.
if (System.Net.IPAddress.TryParse(
    app.Configuration["ReverseProxy:KnownProxy"],
    out var proxyAddress))
{
    app.UseForwardedHeaders(
        new Microsoft.AspNetCore.Builder.ForwardedHeadersOptions
        {
            ForwardedHeaders =
                Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor |
                Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto,
            KnownProxies = { proxyAddress },
            ForwardLimit = 1
        });
}


if (bootstrapAdmin && !app.Environment.IsDevelopment())
{
    throw new InvalidOperationException(
        "L'initialisation Admin est interdite hors développement.");
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(exceptionApp =>
    {
        exceptionApp.Run(async context =>
        {
            context.Response.StatusCode =
                StatusCodes.Status500InternalServerError;

            context.Response.Headers.CacheControl = "no-store";

            if (context.Request.Path.StartsWithSegments(
                "/api",
                StringComparison.OrdinalIgnoreCase))
            {
                context.Response.ContentType = "application/json";

                await context.Response.WriteAsJsonAsync(new
                {
                    Message = "Une erreur interne est survenue."
                });
            }
            else
            {
                context.Response.ContentType =
                    "text/html; charset=utf-8";

                await context.Response.WriteAsync(
                    "<!DOCTYPE html>" +
                    "<html lang=\"fr\">" +
                    "<head>" +
                    "<meta charset=\"utf-8\">" +
                    "<meta name=\"viewport\" " +
                    "content=\"width=device-width, initial-scale=1\">" +
                    "<title>Erreur - Esportify+</title>" +
                    "</head>" +
                    "<body>" +
                    "<main>" +
                    "<h1>Une erreur est survenue.</h1>" +
                    "<p>Veuillez réessayer ultérieurement.</p>" +
                    "</main>" +
                    "</body>" +
                    "</html>");
            }
        });
    });
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

if (app.Environment.IsProduction())
{
    app.UseHsts();
}

app.UseHttpsRedirection();

app.Use(ApplySecurityHeaders);

app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();

// Doit rester après UseRouting pour retrouver
// les métadonnées des endpoints.
app.UseRateLimiter();

app.UseAuthorization();

app.MapControllers();
app.MapRazorPages();

// Renouvellement explicite apres interaction utilisateur.
app.MapPost("/session/activity", async (
    HttpContext context,
    Microsoft.AspNetCore.Antiforgery.IAntiforgery antiforgery) =>
{
    context.Response.Headers.CacheControl = "no-store";

    var auth = await context.AuthenticateAsync(
        IdentityConstants.ApplicationScheme);

    if (!auth.Succeeded || auth.Principal is null
        || auth.Properties is null)
    {
        return Results.Unauthorized();
    }

    try
    {
        await antiforgery.ValidateRequestAsync(context);
    }
    catch (Microsoft.AspNetCore.Antiforgery.AntiforgeryValidationException)
    {
        return Results.BadRequest();
    }

    var minutes = auth.Principal.IsInRole("Admin") ? 15 : 60;

    auth.Properties.IssuedUtc = DateTimeOffset.UtcNow;
    auth.Properties.ExpiresUtc =
        DateTimeOffset.UtcNow.AddMinutes(minutes);

    await context.SignInAsync(
        IdentityConstants.ApplicationScheme,
        auth.Principal,
        auth.Properties);

    return Results.Ok(new { seconds = minutes * 60 });
});

// Verification de session sans renouvellement d'inactivite.
app.MapGet("/session/status", async (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";

    var auth = await context.AuthenticateAsync(
        IdentityConstants.ApplicationScheme);

    if (!auth.Succeeded || auth.Properties is null
        || !auth.Properties.Items.TryGetValue(
            "esportify-idle-deadline", out var value)
        || !long.TryParse(value, out var deadline))
    {
        return Results.Unauthorized();
    }

    var remaining = deadline -
        DateTimeOffset.UtcNow.ToUnixTimeSeconds();

    if (remaining <= 0)
    {
        return Results.Unauthorized();
    }

    return Results.Ok(new { seconds = remaining });
});


if (!app.Environment.IsEnvironment(AppEnvironmentNames.Testing) &&
    !app.Environment.IsEnvironment("Migration"))
{
    using var scope = app.Services.CreateScope();

    await IdentitySeeder.InitializeAsync(
        scope.ServiceProvider);
}

if (bootstrapAdmin)
{
    using var scope = app.Services.CreateScope();

    await AdminBootstrapper.InitializeAsync(
        scope.ServiceProvider);

    return;
}

await app.RunAsync();

// ESPORTIFY-DOC-LOCAL : Configure la connexion PostgreSQL du contexte AppDbContext à partir de la chaîne de connexion de l’application.
static void ConfigureDatabase(WebApplicationBuilder builder)
{
    if (builder.Environment.IsEnvironment(AppEnvironmentNames.Testing))
    {
        return;
    }

    var connectionString = builder.Configuration
        .GetConnectionString("DefaultConnection");

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "La connexion PostgreSQL 'DefaultConnection' est manquante.");
    }

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseNpgsql(connectionString));
}

// Configuration de la persistance des clés Data Protection.
// ESPORTIFY-DOC-LOCAL : Configure le stockage des clés Data Protection, avec un chemin configurable pour la persistance.
static void ConfigureDataProtection(WebApplicationBuilder builder)
{
    if (builder.Environment.IsEnvironment(AppEnvironmentNames.Testing))
    {
        return;
    }

    var configuredPath =
        builder.Configuration["DataProtection:KeysPath"];

    // Conserver le comportement existant si aucun chemin
    // de stockage spécifique n'est configuré.
    if (string.IsNullOrWhiteSpace(configuredPath))
    {
        return;
    }

    if (!Path.IsPathFullyQualified(configuredPath))
    {
        throw new InvalidOperationException(
            "Le chemin des clés Data Protection doit être absolu.");
    }

    var keysDirectory = new DirectoryInfo(
        Path.GetFullPath(configuredPath));

    keysDirectory.Create();

    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(keysDirectory);
}

// ESPORTIFY-DOC-LOCAL : Configure ASP.NET Core Identity, les exigences de mot de passe, les comptes confirmés, le verrouillage et la durée des jetons.
static void ConfigureIdentity(WebApplicationBuilder builder)
{
    builder.Services.AddIdentityCore<AppUser>(options =>
    {
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireNonAlphanumeric = true;

        options.User.RequireUniqueEmail = true;
        options.SignIn.RequireConfirmedEmail = true;

        options.Lockout.DefaultLockoutTimeSpan =
            TimeSpan.FromMinutes(15);

        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.AllowedForNewUsers = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders()
    .AddTokenProvider<EsportifyEmailConfirmationTokenProvider<AppUser>>("EsportifyEmailConfirmation");

    builder.Services.Configure<DataProtectionTokenProviderOptions>(
        options =>
        {
            options.TokenLifespan = TimeSpan.FromMinutes(30);
        });

    builder.Services.Configure<SecurityStampValidatorOptions>(
        options =>
        {
            options.ValidationInterval =
                TimeSpan.FromMinutes(1);
        });
}

// ESPORTIFY-DOC-LOCAL : Configure les cookies d’authentification, leur sécurité et le comportement des redirections.
static void ConfigureAuthentication(
    WebApplicationBuilder builder)
{
    builder.Services.AddAuthentication(
        IdentityConstants.ApplicationScheme)
        .AddIdentityCookies();

    builder.Services.Configure<CookieAuthenticationOptions>(
        IdentityConstants.ApplicationScheme,
        options =>
        {
            options.LoginPath = "/Connexion";
            options.AccessDeniedPath = "/AccesRefuse";

            options.Cookie.HttpOnly = true;

            options.Cookie.SecurePolicy =
                CookieSecurePolicy.Always;

            options.Cookie.SameSite = SameSiteMode.Lax;

            // Expiration des sessions selon les privileges.
            options.ExpireTimeSpan = TimeSpan.FromHours(1);
            options.SlidingExpiration = false;

            options.Events.OnSigningIn = context =>
            {
                var minutes = context.Principal?.IsInRole("Admin") == true
                    ? 15 : 60;

                var now = DateTimeOffset.UtcNow;
                var deadline = now.AddMinutes(minutes);

                context.Properties.IssuedUtc = now;
                context.Properties.ExpiresUtc = deadline;

                context.Properties.Items["esportify-idle-deadline"] =
                    deadline.ToUnixTimeSeconds().ToString(
                        System.Globalization.CultureInfo.InvariantCulture);

                return Task.CompletedTask;
            };

            // Conserver le controle SecurityStamp d'Identity.
            var previousValidator = options.Events.OnValidatePrincipal;

            options.Events.OnValidatePrincipal = async context =>
            {
                if (!context.Properties.Items.TryGetValue(
                        "esportify-idle-deadline", out var value)
                    || !long.TryParse(value, out var deadline)
                    || DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= deadline)
                {
                    context.RejectPrincipal();

                    await Microsoft.AspNetCore.Authentication
                        .AuthenticationHttpContextExtensions.SignOutAsync(
                            context.HttpContext,
                            IdentityConstants.ApplicationScheme);

                    return;
                }

                await previousValidator(context);
            };
        });
}

// ESPORTIFY-DOC-LOCAL : Configure le cookie et l’en-tête de protection contre les requêtes intersites falsifiées.
static void ConfigureAntiforgery(
    WebApplicationBuilder builder)
{
    builder.Services.AddAntiforgery(options =>
    {
        options.HeaderName = "X-CSRF-TOKEN";

        options.Cookie.SecurePolicy =
            CookieSecurePolicy.Always;

        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
    });
}

// ESPORTIFY-DOC-LOCAL : Enregistre les politiques de limitation des requêtes d’écriture de l’application.
static void ConfigureRateLimiting(
    WebApplicationBuilder builder)
{
    var loginPermitLimit =
        builder.Environment.IsEnvironment(AppEnvironmentNames.Testing)
            ? 500
            : 10;

    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode =
            StatusCodes.Status429TooManyRequests;

        // ESPORTIFY-DOC-LOCAL : Ajoute une politique de limitation selon le nom, le nombre de requêtes permis et la fenêtre temporelle.
        void AddWritePolicy(
            string name,
            int permitLimit,
            TimeSpan window)
        {
            options.AddPolicy(name, context =>
                CreateWriteRatePartition(
                    context,
                    name,
                    permitLimit,
                    window));
        }

        AddWritePolicy("register", 5, TimeSpan.FromMinutes(10));
        AddWritePolicy("Login", loginPermitLimit, TimeSpan.FromMinutes(5));
        AddWritePolicy("resend-confirmation", 5, TimeSpan.FromMinutes(10));
        AddWritePolicy("password-reset-request", 5, TimeSpan.FromMinutes(10));
        AddWritePolicy("password-reset-confirm", 10, TimeSpan.FromMinutes(10));
    });
}

// ESPORTIFY-DOC-LOCAL : Construit la partition de limitation des requêtes selon la politique et le contexte HTTP.
static RateLimitPartition<string> CreateWriteRatePartition(
    HttpContext context,
    string policyName,
    int permitLimit,
    TimeSpan window)
{
    if (!HttpMethods.IsPost(context.Request.Method))
    {
        return RateLimitPartition.GetNoLimiter(
            $"read:{policyName}");
    }

    var ipAddress =
        context.Connection.RemoteIpAddress?.ToString()
        ?? "unknown";

    var partitionKey = $"{policyName}:{ipAddress}";

    return RateLimitPartition.GetFixedWindowLimiter(
        partitionKey,
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = window,
            QueueLimit = 0,
            AutoReplenishment = true
        });
}

// ESPORTIFY-DOC-LOCAL : Ajoute les en-têtes HTTP de protection et les directives de cache applicables, puis poursuit le pipeline.
static async Task ApplySecurityHeaders(
    HttpContext context,
    RequestDelegate next)
{
    context.Response.OnStarting(() =>
    {
        var headers = context.Response.Headers;

        headers["X-Content-Type-Options"] = "nosniff";

        headers["Referrer-Policy"] =
            "strict-origin-when-cross-origin";

        headers["Permissions-Policy"] =
            "camera=(), microphone=(), geolocation=()";

        headers["X-Frame-Options"] = "DENY";

        // Politique CSP restrictive.
        headers["Content-Security-Policy"] =
            "default-src 'self'; " +
            "script-src 'self'; " +
            "script-src-attr 'none'; " +
            "style-src 'self'; " +
            "style-src-attr 'none'; " +
            "img-src 'self' data:; " +
            "font-src 'self'; " +
            "connect-src 'self'; " +
            "media-src 'self'; " +
            "manifest-src 'self'; " +
            "frame-src 'none'; " +
            "worker-src 'self'; " +
            "frame-ancestors 'none'; " +
            "object-src 'none'; " +
            "base-uri 'self'; " +
            "form-action 'self'";

        if (context.User.Identity?.IsAuthenticated == true)
        {
            headers["Cache-Control"] = "private, no-store";
        }

        // Les pages contenant des jetons ne doivent pas divulguer leur URL.
        if (context.Request.Path.StartsWithSegments(
                "/ReinitialiserMotDePasse",
                StringComparison.OrdinalIgnoreCase) ||
            context.Request.Path.StartsWithSegments(
                "/MotDePasseOublie",
                StringComparison.OrdinalIgnoreCase) ||
            context.Request.Path.StartsWithSegments(
                "/ConfirmerEmail",
                StringComparison.OrdinalIgnoreCase))
        {
            headers["Referrer-Policy"] = "no-referrer";
            headers["Cache-Control"] = "no-store";
        }

        return Task.CompletedTask;
    });

    await next(context);
}

// Point d'entrée pour les tests d'intégration.
/// <summary>Composant C# Program.</summary>
/// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
public partial class Program
{
    /// <summary>Initialise une instance de Program avec les dépendances indiquées par la signature.</summary>
    /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
    protected Program()
    {
    }
}

namespace Esportify.Api
{
    /// <summary>Constantes des noms d’environnements utilisés par l’application.</summary>
    internal static class AppEnvironmentNames
    {
        /// <summary>Constante Testing de type string.</summary>
        /// <remarks>Référence structurelle issue de l’analyse syntaxique ; description fonctionnelle à valider.</remarks>
        public const string Testing = "Testing";
    }
}
