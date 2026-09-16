using Microsoft.EntityFrameworkCore;
using Portail3R.Data.Entities;

namespace Portail3R.Data;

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
    public async Task<string> InscrireAsync(
        uint idCitoyen,
        uint idActivite)
    {
        await using var context =
            await _contextFactory.CreateDbContextAsync();

        // Vérifie si une inscription existe déjà.
        var inscription = await context.Inscriptions
            .FirstOrDefaultAsync(i =>
                i.IdCitoyen == idCitoyen &&
                i.IdActivite == idActivite);

        // Le citoyen ne s'est jamais inscrit à cette activité.
        if (inscription is null)
        {
            var nouvelleInscription = new Inscription
            {
                IdCitoyen = idCitoyen,
                IdActivite = idActivite,
                Statut = "confirmee",
                DateInscription = DateTime.Now
            };

            context.Inscriptions.Add(nouvelleInscription);

            await context.SaveChangesAsync();

            return "Vous etes maintenant inscrit à cette activité!";
        }

        // Le citoyen est déjà inscrit à cette activité.
        if (inscription.Statut == "confirmee")
        {
            return "Vous etes deja inscrit à cette activité!";
        }

        // Le citoyen s'était désinscrit.
        // On réactive son ancienne inscription.
        if (inscription.Statut == "annulee")
        {
            inscription.Statut = "confirmee";
            inscription.DateAnnulation = null;
            inscription.DateInscription = DateTime.Now;

            await context.SaveChangesAsync();

            return "Vous etes maintenant reinscrit à cette activité!";
        }

        return "Erreur!";
    }

    // Désinscrit un citoyen d'une activité.
    public async Task<string> DesinscrireAsync(
        uint idCitoyen,
        uint idActivite)
    {
        await using var context =
            await _contextFactory.CreateDbContextAsync();

        // Recherche l'inscription.
        var inscription = await context.Inscriptions
            .FirstOrDefaultAsync(i =>
                i.IdCitoyen == idCitoyen &&
                i.IdActivite == idActivite);

        // Aucune inscription n'existe.
        if (inscription is null)
        {
            return "Introuvable!";
        }

        // L'inscription est déjà annulée.
        if (inscription.Statut == "annulee")
        {
            return "L'Activité est deja annulé!";
        }

        // L'inscription existe et est confirmée.
        // On l'annule sans supprimer la ligne. (Voir ligne 16-17)
        inscription.Statut = "annulee";
        inscription.DateAnnulation = DateTime.Now;

        await context.SaveChangesAsync();

        return "Vous etes desinscrit de cette activité!";
    }
}