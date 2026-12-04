using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Portail3R.Components;
using Portail3R.Data;
using Portail3R.Services;
using Microsoft.AspNetCore.Identity;
using MudBlazor.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddAntiforgery();

builder.Services.AddLocalization(options =>
{
    options.ResourcesPath = "Resources";
});

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/connexion-admin";
        options.AccessDeniedPath = "/acces-refuse";

        options.Cookie.Name = "Portail3R.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        options.SlidingExpiration = true;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
    });

builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

// Services de l’application
builder.Services.AddScoped<ActiviteRepository>();
builder.Services.AddScoped<AdministrateurRepository>();
builder.Services.AddScoped<InscriptionRepository>();
builder.Services.AddScoped<LogRepository>();

builder.Services.Configure<MailjetOptions>(
    builder.Configuration.GetSection("Mailjet"));

builder.Services.AddScoped<InscriptionService>();
builder.Services.AddScoped<MailjetEmailService>();

builder.Services.AddSingleton<PlacesNotifier>();
builder.Services.AddHostedService<ExpirationReservationsService>();
builder.Services.AddHostedService<AnonymisationService>();

builder.Services.AddHttpClient<AdressesToCoordsService>(client =>
{
    client.BaseAddress = new Uri("https://nominatim.openstreetmap.org/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Portail3R/1.0");
});

// MudBlazor
builder.Services.AddMudServices();

// Base de données
var connectionString =
    builder.Configuration.GetConnectionString("EngagementCitoyen")
    ?? throw new InvalidOperationException(
        "La chaîne de connexion EngagementCitoyen est introuvable.");

builder.Services.AddDbContextFactory<EngagementCitoyenDbContext>(options =>
    options.UseMySql(
        connectionString,
        new MySqlServerVersion(new Version(8, 0, 40)),
        mySqlOptions => mySqlOptions.EnableRetryOnFailure(
            maxRetryCount: 5,
            maxRetryDelay: TimeSpan.FromSeconds(10),
            errorNumbersToAdd: null)));

var app = builder.Build();

// Langues prises en charge
var languesSupportees = new[] { "fr-CA", "en-CA" };

var optionsLocalisation = new RequestLocalizationOptions()
    .SetDefaultCulture("fr-CA")
    .AddSupportedCultures(languesSupportees)
    .AddSupportedUICultures(languesSupportees);

// Pipeline HTTP
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

// En production, assure-toi que le site est servi en HTTPS.
// app.UseHttpsRedirection();

app.UseRequestLocalization(optionsLocalisation);

app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();

// Changement de langue
app.MapGet("/Culture/Set", (
    string? culture,
    string? returnUrl,
    HttpContext http) =>
{
    var langue = culture?.ToLowerInvariant() switch
    {
        "fr-ca" => "fr-CA",
        "en-ca" => "en-CA",
        _ => null
    };

    if (langue is null)
    {
        return (IResult)Results.BadRequest(
            "Cette langue n’est pas prise en charge.");
    }

    http.Response.Cookies.Append(
        CookieRequestCultureProvider.DefaultCookieName,
        CookieRequestCultureProvider.MakeCookieValue(
            new RequestCulture(langue)),
        new CookieOptions
        {
            Expires = DateTimeOffset.UtcNow.AddYears(1),
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = !app.Environment.IsDevelopment()
        });

    // N’autorise qu’une redirection vers une adresse locale.
    var destination =
        !string.IsNullOrWhiteSpace(returnUrl)
        && returnUrl.StartsWith("/")
        && !returnUrl.StartsWith("//")
            ? returnUrl
            : "/";

    return Results.LocalRedirect(destination);
});

// Calendrier
app.MapGet("/calendrier/{token}.ics", async Task<IResult> (
    string token,
    InscriptionService inscriptions) =>
{
    var evenement = await inscriptions.ObtenirEvenementCalendrierAsync(token);
    if (evenement is null)
    {
        return Results.NotFound();
    }

    var registration = new RegistrationResult(
        true,
        evenement.InscriptionToken,
        "",
        evenement.ActivityName,
        evenement.ActivityDescription,
        evenement.ActivityStart,
        evenement.ActivityEnd,
        evenement.ActivityLocation,
        "");

    return Results.File(
        Encoding.UTF8.GetBytes(
            MailjetEmailService.CreateCalendarContent(registration)),
        "text/calendar",
        "activite.ics");
});

// Connexion administrateur
app.MapPost("/auth/connexion", async (
    HttpContext http,
    IAntiforgery antiforgery,
    AdministrateurRepository administrateurs) =>
{
    await antiforgery.ValidateRequestAsync(http);

    var formulaire = await http.Request.ReadFormAsync();
    var courriel = formulaire["courriel"].ToString().Trim();
    var motDePasse = formulaire["motDePasse"].ToString();

    var administrateur =
        await administrateurs.AuthentifierAdministrateurAsync(
            courriel,
            motDePasse);

    if (administrateur is null)
    {
        return Results.Redirect("/connexion-admin?erreur=1");
    }

    var claims = new[]
    {
        new Claim(
            ClaimTypes.NameIdentifier,
            administrateur.IdAdministrateur.ToString()),
        new Claim(ClaimTypes.Name, administrateur.Courriel),
        new Claim(ClaimTypes.Role, administrateur.Role),
        new Claim("prenom", administrateur.Prenom),
        new Claim("nom", administrateur.Nom)
    };

    var identite = new ClaimsIdentity(
        claims,
        CookieAuthenticationDefaults.AuthenticationScheme);

    var utilisateur = new ClaimsPrincipal(identite);

    await http.SignInAsync(
        CookieAuthenticationDefaults.AuthenticationScheme,
        utilisateur);

    return Results.LocalRedirect("/admin");
});

// Déconnexion
app.MapPost("/auth/deconnexion", async (
    HttpContext http,
    IAntiforgery antiforgery) =>
{
    await antiforgery.ValidateRequestAsync(http);

    await http.SignOutAsync(
        CookieAuthenticationDefaults.AuthenticationScheme);

    return Results.LocalRedirect("/");
}).RequireAuthorization();

// Pages Razor
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// Vérification de la base de données, disponible seulement en développement
if (app.Environment.IsDevelopment())
{
    app.MapGet("/test-bd", async (
        IDbContextFactory<EngagementCitoyenDbContext> contextFactory) =>
    {
        await using var dbContext =
            await contextFactory.CreateDbContextAsync();

        var connexionReussie =
            await dbContext.Database.CanConnectAsync();

        return connexionReussie
            ? Results.Ok("Connexion MySQL réussie!")
            : Results.Problem("Impossible de joindre MySQL.");
    });
}

app.Run();