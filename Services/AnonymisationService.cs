using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Portail3R.Data;
using Portail3R.Data.Entities;

namespace Portail3R.Services;

public sealed class AnonymisationService(
    IDbContextFactory<EngagementCitoyenDbContext> dbFactory,
    ILogger<AnonymisationService> logger) : BackgroundService
{
    public static readonly TimeSpan DelaiConservation = TimeSpan.FromDays(30);
    private static readonly TimeSpan Intervalle = TimeSpan.FromHours(24);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalle);

        try
        {
            // Au démarrage de l'application + 1 fois par jour
            do
            {
                try
                {
                    await AnonymiserAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Échec de l'anonymisation des citoyens.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {

        }
    }

    private async Task AnonymiserAsync(CancellationToken stoppingToken)
    {
        await using var db = await dbFactory.CreateDbContextAsync(stoppingToken);

        var maintenant = DateTime.Now;
        var limite = maintenant - DelaiConservation;

        // Un courriel peut avoir plusieurs inscriptions : on anonymise seulement quand toutes ses inscriptions dépassent les 30 jours.
        var citoyens = await db.Citoyens
            .Include(c => c.Inscriptions)
            .Where(c => c.DateAnonymisation == null
                && c.Inscriptions.Any()
                && c.Inscriptions.All(i => i.IdActiviteNavigation.DateHeureFin < limite))
            .ToListAsync(stoppingToken);

        if (citoyens.Count == 0)
            return;

        foreach (var citoyen in citoyens)
        {
            citoyen.Prenom = "Anonyme";
            citoyen.Nom = "Anonyme";
            // Le courriel doit rester unique (sinon erreur BD)
            citoyen.Courriel = $"anonyme-{citoyen.IdCitoyen}@anonyme.invalid";
            citoyen.DateAnonymisation = maintenant;

            // Le lien reçu par courriel ne doit plus mener à l'inscription
            foreach (var inscription in citoyen.Inscriptions)
            {
                inscription.TokenDesinscription = CreerToken();
                inscription.DateModification = maintenant;
            }

            // Trace vérifiable dans /admin/Logs, sans aucune donnée personnelle
            db.Logs.Add(new Log
            {
                TableChange = "Citoyen",
                AdminResponsable = "Anonymisation Service",
                NomChangement = $"Citoyen #{citoyen.IdCitoyen}",
                DateChangement = maintenant,
                NatureChangement = "Anonymiser"
            });
        }

        await db.SaveChangesAsync(stoppingToken);

        logger.LogInformation("{Nombre} citoyen(s) anonymisé(s).", citoyens.Count);
    }

    private static string CreerToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
}
