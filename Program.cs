using Microsoft.EntityFrameworkCore;
using Portail3R.Components;
using Portail3R.Data;
using Portail3R.Services;
using GoogleMapsComponents;


// dotnet user-secrets init
// dotnet user-secrets set "ConnectionStrings:EngagementCitoyen" "Server=cours.cegep3r.info;Port=3306;Database=a2026_420517ri_gr2-eq1;User ID=1372735;Password=1372735;"

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Ajout du service d'activité
builder.Services.AddSingleton<ActivityService>();
builder.Services.AddScoped<ActiviteRepository>();
builder.Services.AddScoped<AdministrateurRepository>();
builder.Services.AddScoped<InscriptionRepository>();
builder.Services.Configure<MailjetOptions>(builder.Configuration.GetSection("Mailjet"));
builder.Services.AddScoped<MailjetEmailService>();
builder.Services.AddHttpClient<AdressesToCoordsService>(client =>
{
    client.BaseAddress = new Uri("https://nominatim.openstreetmap.org/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Portail3R/1.0");
});

// Service Google Maps
builder.Services.AddBlazorGoogleMaps("AIzaSyCIAEQSi9DmQNZ8R-hk-ZBh3-GYU-r3lZk");

// Ajout du contexte BD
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

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

// app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// test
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

app.Run();