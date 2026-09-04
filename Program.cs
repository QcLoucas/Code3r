using Portail3R.Components;
using Portail3R.Services;
using GoogleMapsComponents;
// using Portail3R.Data;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Ajout du service d'activité
builder.Services.AddSingleton<ActivityService>();

// Service Google Maps
builder.Services.AddBlazorGoogleMaps("AIzaSyCIAEQSi9DmQNZ8R-hk-ZBh3-GYU-r3lZk");

// Ajout du contexte BD


var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();


app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
