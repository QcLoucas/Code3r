using Microsoft.EntityFrameworkCore;
using Portail3R.Components;
using Portail3R.Data;
using Portail3R.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Ajout du service d'activité
builder.Services.AddSingleton<ActivityService>();

// Ajout du contexte BD
var connectionString =
    builder.Configuration.GetConnectionString("EngagementCitoyen")
    ?? throw new InvalidOperationException(
        "La chaîne de connexion EngagementCitoyen est introuvable.");

builder.Services.AddDbContextFactory<EngagementCitoyenDbContext>(options =>
    options.UseMySql(
        connectionString,
        new MySqlServerVersion(new Version(8, 0, 40))));

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

// test
// app.MapGet("/test-bd", async (
//     IDbContextFactory<EngagementCitoyenDbContext> contextFactory) =>
// {
//     await using var dbContext =
//         await contextFactory.CreateDbContextAsync();

//     var connexionReussie =
//         await dbContext.Database.CanConnectAsync();

//     return connexionReussie
//         ? Results.Ok("Connexion MySQL réussie!")
//         : Results.Problem("Impossible de joindre MySQL.");
// });

app.Run();