using Microsoft.EntityFrameworkCore;
using Portail3R.Data.Entities;
using Portail3R.Services;

namespace Portail3R.Data;

public sealed class ActiviteRepository(
    IDbContextFactory<EngagementCitoyenDbContext> contextFactory,
    AdressesToCoordsService adressesToCoords)
{
    private static readonly HashSet<string> StatutsPermis =
        new(StringComparer.Ordinal)
        {
            "ouverte",
            "complete",
            "terminee",
            "annulee"
        };

    public async Task<List<Activite>> ObtenirToutesAsync()
    {
        await using var context =
            await contextFactory.CreateDbContextAsync();

        return await context.Activites
            .AsNoTracking()
            .OrderBy(a => a.DateHeureDebut)
            .ToListAsync();
    }

    public async Task AjouterAsync(Activite activite, uint idAdministrateur)
    {
        activite.Statut = "ouverte";
        ValiderActivite(activite);

        await using var context =
            await contextFactory.CreateDbContextAsync();

        activite.Coordonnees =
            await ObtenirCoordonneesAsync(activite.Lieu);

        activite.IdAdministrateur = idAdministrateur;
        activite.Statut = "ouverte";

        context.Activites.Add(activite);
        await context.SaveChangesAsync();
    }

    public async Task ModifierAsync(Activite modification)
    {
        ValiderActivite(modification);

        await using var context =
            await contextFactory.CreateDbContextAsync();

        var activite = await context.Activites
            .FirstOrDefaultAsync(a =>
                a.IdActivite == modification.IdActivite);

        if (activite is null)
        {
            throw new InvalidOperationException(
                "L’activité demandée n’existe pas.");
        }

        var inscriptionsConfirmees =
            await context.Inscriptions.CountAsync(i =>
                i.IdActivite == activite.IdActivite &&
                i.Statut == "confirmee");

        if (modification.NombrePlaces < (uint)inscriptionsConfirmees)

        if (modification.NombrePlaces < inscriptionsConfirmees)
        {
            throw new InvalidOperationException(
                $"Le nombre de places ne peut pas être inférieur aux " +
                $"{inscriptionsConfirmees} inscriptions confirmées.");
        }

        if (!string.Equals(
                activite.Lieu,
                modification.Lieu,
                StringComparison.OrdinalIgnoreCase))
        {
            activite.Coordonnees =
                await ObtenirCoordonneesAsync(modification.Lieu);
        }

        activite.Nom = modification.Nom;
        activite.Description = modification.Description;
        activite.DateHeureDebut = modification.DateHeureDebut;
        activite.DateHeureFin = modification.DateHeureFin;
        activite.Lieu = modification.Lieu;
        activite.NombrePlaces = modification.NombrePlaces;
        activite.UrlImage = modification.UrlImage;
        activite.Statut = modification.Statut;

        await context.SaveChangesAsync();
    }

    public async Task AnnulerAsync(uint idActivite)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync();

        var activite = await context.Activites
            .FirstOrDefaultAsync(a => a.IdActivite == idActivite);

        if (activite is null)
        {
            throw new InvalidOperationException(
                "L’activité demandée n’existe pas.");
        }

        activite.Statut = "annulee";
        await context.SaveChangesAsync();
    }

    private async Task<string> ObtenirCoordonneesAsync(string lieu)
    {
        var coordinates =
            await adressesToCoords.GetCoordinatesAsync(lieu);

        if (string.IsNullOrWhiteSpace(coordinates))
        {
            throw new InvalidOperationException(
                $"Impossible de trouver les coordonnées GPS pour l’adresse : {lieu}");
        }

        return coordinates.Trim('[', ']', ' ');
    }

    private static void ValiderActivite(Activite activite)
    {
        if (string.IsNullOrWhiteSpace(activite.Nom))
            throw new InvalidOperationException("Le nom est obligatoire.");

        if (string.IsNullOrWhiteSpace(activite.Lieu))
            throw new InvalidOperationException("Le lieu est obligatoire.");

        if (activite.NombrePlaces == 0)
            throw new InvalidOperationException(
                "Le nombre de places doit être supérieur à zéro.");

        if (activite.DateHeureFin <= activite.DateHeureDebut)
            throw new InvalidOperationException(
                "La fin doit être postérieure au début.");

        if (!StatutsPermis.Contains(activite.Statut))
            throw new InvalidOperationException("Le statut est invalide.");
    }

    internal async Task AjouterAsync(string nom, string description, DateTime debut, DateTime fin, string adresse, int value, string imageUrl)
    {
        throw new NotImplementedException();
    }
}