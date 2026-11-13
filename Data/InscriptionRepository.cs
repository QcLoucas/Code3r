using Microsoft.EntityFrameworkCore;
using Portail3R.Data.Entities;
using System.Security.Cryptography;

namespace Portail3R.Data;

public sealed record RegistrationResult(
    bool IsNewRegistration,
    string InscriptionToken,
    string RecipientEmail,
    string ActivityName,
    string? ActivityDescription,
    DateTime ActivityStart,
    DateTime ActivityEnd,
    string ActivityLocation,
    string Message);

public sealed record CalendarEventResult(
    string ActivityName,
    string? ActivityDescription,
    DateTime ActivityStart,
    DateTime ActivityEnd,
    string ActivityLocation,
    string InscriptionToken);

public class InscriptionRepository
{
    private readonly IDbContextFactory<EngagementCitoyenDbContext> _contextFactory;

    public InscriptionRepository(
        IDbContextFactory<EngagementCitoyenDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    // Garder l'inscription à une activité meme si la personne se desinscrit
    // Seulement changer le status pour eviter 23423543534 ID d'inscription.

    // Recherche un citoyen et une activité
    public async Task<Inscription?> ObtenirInscriptionAsync(
        uint idCitoyen,
        uint idActivite)
    {
        await using var context =
            await _contextFactory.CreateDbContextAsync();

        return await context.Inscriptions
            .FirstOrDefaultAsync(i =>
                i.IdCitoyen == idCitoyen &&
                i.IdActivite == idActivite);
    }

    // Inscrit un citoyen a une activité
    // public async Task<string> InscrireAsync(
    //     uint idCitoyen,
    //     uint idActivite)
    // {
    //     await using var context =
    //         await _contextFactory.CreateDbContextAsync();

    //     // Vérifie si une inscription existe déjà.
    //     var inscription = await context.Inscriptions
    //         .FirstOrDefaultAsync(i =>
    //             i.IdCitoyen == idCitoyen &&
    //             i.IdActivite == idActivite);

    //     // Le citoyen ne s'est jamais inscrit à cette activité.
    //     if (inscription is null)
    //     {
    //         var nouvelleInscription = new Inscription
    //         {
    //             IdCitoyen = idCitoyen,
    //             IdActivite = idActivite,
    //             TokenDesinscription = CreateUnsubscribeToken(),
    //             Statut = "confirmee",
    //             DateInscription = DateTime.Now
    //         };

    //         context.Inscriptions.Add(nouvelleInscription);

    //         await context.SaveChangesAsync();

    //         return "Vous etes maintenant inscrit à cette activité!";
    //     }

    //     // Le citoyen est déjà inscrit à cette activité.
    //     if (inscription.Statut == "confirmee")
    //     {
    //         return "Vous etes deja inscrit à cette activité!";
    //     }

    //     // Le citoyen s'était désinscrit.
    //     // On réactive son ancienne inscription.
    //     if (inscription.Statut == "annulee")
    //     {
    //         inscription.Statut = "confirmee";
    //         inscription.DateAnnulation = null;
    //         inscription.DateInscription = DateTime.Now;

    //         await context.SaveChangesAsync();

    //         return "Vous etes maintenant reinscrit à cette activité!";
    //     }

    //     return "Erreur!";
    // }

    public async Task<RegistrationResult> InscrireCitoyenAsync(
        uint idActivite,
        string prenom,
        string nom,
        string courriel)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var executionStrategy = context.Database.CreateExecutionStrategy();

        return await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await context.Database.BeginTransactionAsync();

            courriel = courriel.Trim().ToLowerInvariant();

            var activite = await context.Activites
                .FirstOrDefaultAsync(a => a.IdActivite == idActivite)
                ?? throw new InvalidOperationException("L'activité demandée est introuvable.");

            var citoyen = await context.Citoyens
                .FirstOrDefaultAsync(c => c.Courriel == courriel);

            if (citoyen is null)
            {
                citoyen = new Citoyen
                {
                    Prenom = prenom.Trim(),
                    Nom = nom.Trim(),
                    Courriel = courriel
                };

                context.Citoyens.Add(citoyen);
                await context.SaveChangesAsync();
            }

            var inscription = await context.Inscriptions
                .FirstOrDefaultAsync(i =>
                    i.IdCitoyen == citoyen.IdCitoyen &&
                    i.IdActivite == idActivite);

            if (inscription is not null && inscription.Statut == "confirmee")
            {
                await transaction.CommitAsync();

                return new RegistrationResult(
                    false,
                    inscription.TokenDesinscription,
                    citoyen.Courriel,
                    activite.Nom,
                    activite.Description,
                    activite.DateHeureDebut,
                    activite.DateHeureFin,
                    activite.Lieu,
                    "Vous êtes déjà inscrit à cette activité!");
            }

            var message = "Vous êtes maintenant inscrit à cette activité!";

            if (inscription is not null && inscription.Statut == "annulee")
            {
                inscription.Statut = "confirmee";
                inscription.DateAnnulation = null;
                inscription.DateInscription = DateTime.Now;
                message = "Vous êtes maintenant réinscrit à cette activité!";
            }
            else
            {
                inscription = new Inscription
                {
                    IdCitoyen = citoyen.IdCitoyen,
                    IdActivite = idActivite,
                    TokenDesinscription = CreateUnsubscribeToken(),
                    Statut = "confirmee",
                    DateInscription = DateTime.Now
                };
                context.Inscriptions.Add(inscription);
            }

            await context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new RegistrationResult(
                true,
                inscription.TokenDesinscription,
                citoyen.Courriel,
                activite.Nom,
                activite.Description,
                activite.DateHeureDebut,
                activite.DateHeureFin,
                activite.Lieu,
                message);
        });
    }

    // Désinscrit un citoyen d'une activité.
    // public async Task<string> DesinscrireAsync(
    //     uint idCitoyen,
    //     uint idActivite)
    // {
    //     await using var context =
    //         await _contextFactory.CreateDbContextAsync();

    //     // Recherche l'inscription.
    //     var inscription = await context.Inscriptions
    //         .FirstOrDefaultAsync(i =>
    //             i.IdCitoyen == idCitoyen &&
    //             i.IdActivite == idActivite);

    //     // Aucune inscription n'existe.
    //     if (inscription is null)
    //     {
    //         return "Introuvable!";
    //     }

    //     // L'inscription est déjà annulée.
    //     if (inscription.Statut == "annulee")
    //     {
    //         return "L'Activité est deja annulé!";
    //     }

    //     // L'inscription existe et est confirmée.
    //     // On l'annule sans supprimer la ligne. (Voir ligne 16-17)
    //     inscription.Statut = "annulee";
    //     inscription.DateAnnulation = DateTime.Now;

    //     await context.SaveChangesAsync();

    //     return "Vous etes desinscrit de cette activité!";
    // }

    public async Task<string> DesinscrireAsync(string tokenDesinscription)
    {
        await using var context =
            await _contextFactory.CreateDbContextAsync();

        var inscription = await context.Inscriptions
            .FirstOrDefaultAsync(i => i.TokenDesinscription == tokenDesinscription);

        if (inscription is null)
        {
            return "Introuvable!";
        }

        if (inscription.Statut == "annulee")
        {
            return "L'activité est déjà annulée!";
        }

        inscription.Statut = "annulee";
        inscription.DateAnnulation = DateTime.Now;
        await context.SaveChangesAsync();

        return "Vous êtes désinscrit de cette activité!";
    }

    public async Task<CalendarEventResult?> ObtenirEvenementCalendrierAsync(
        string tokenDesinscription)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        return await (
            from inscription in context.Inscriptions
            join activite in context.Activites
                on inscription.IdActivite equals activite.IdActivite
            where inscription.TokenDesinscription == tokenDesinscription
                  && inscription.Statut == "confirmee"
            select new CalendarEventResult(
                activite.Nom,
                activite.Description,
                activite.DateHeureDebut,
                activite.DateHeureFin,
                activite.Lieu,
                inscription.TokenDesinscription))
            .FirstOrDefaultAsync();
    }

    private static string CreateUnsubscribeToken()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32))
            .ToLowerInvariant();
    }
}

                    