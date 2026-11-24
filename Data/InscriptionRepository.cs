using Microsoft.EntityFrameworkCore;
using Portail3R.Data.Entities;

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
    string Message)
{
    public string Statut { get; init; } = StatutInscription.Confirmee;
    public DateTime? DateExpiration { get; init; }
}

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

    public InscriptionRepository(IDbContextFactory<EngagementCitoyenDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<Inscription?> ObtenirInscriptionAsync(uint idCitoyen, uint idActivite)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        return await context.Inscriptions
            .AsNoTracking()
            .FirstOrDefaultAsync(i =>
                i.IdCitoyen == idCitoyen &&
                i.IdActivite == idActivite);
    }

    public async Task<uint?> ObtenirIdActiviteParTokenAsync(string token)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        return await context.Inscriptions
            .Where(i => i.TokenDesinscription == token)
            .Select(i => (uint?)i.IdActivite)
            .FirstOrDefaultAsync();
    }

    public async Task<List<uint>> ObtenirActivitesAvecReservationsExpireesAsync(DateTime maintenant)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        return await context.Inscriptions
            .Where(i =>
                (i.Statut == StatutInscription.EnAttente ||
                 i.Statut == StatutInscription.FileNonConfirmee) &&
                i.DateExpiration < maintenant)
            .Select(i => i.IdActivite)
            .Distinct()
            .ToListAsync();
    }

    public async Task<CalendarEventResult?> ObtenirEvenementCalendrierAsync(string tokenDesinscription)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        return await (
            from inscription in context.Inscriptions
            join activite in context.Activites
                on inscription.IdActivite equals activite.IdActivite
            where inscription.TokenDesinscription == tokenDesinscription
                  && inscription.Statut == StatutInscription.Confirmee
            select new CalendarEventResult(
                activite.Nom,
                activite.Description,
                activite.DateHeureDebut,
                activite.DateHeureFin,
                activite.Lieu,
                inscription.TokenDesinscription))
            .FirstOrDefaultAsync();
    }

    public async Task<T> ExecuterAvecVerrouAsync<T>(
        uint idActivite,
        Func<InscriptionTransaction, Task<T>> action)
    {
        await using var contextStrategie = await _contextFactory.CreateDbContextAsync();
        var strategie = contextStrategie.Database.CreateExecutionStrategy();

        return await strategie.ExecuteAsync(async () =>
        {
            await using var context = await _contextFactory.CreateDbContextAsync();
            await using var transaction = await context.Database.BeginTransactionAsync();

            var activite = (await context.Activites
                    .FromSqlInterpolated(
                        $"SELECT * FROM activite WHERE id_activite = {idActivite} FOR UPDATE")
                    .ToListAsync())
                .FirstOrDefault()
                ?? throw new InvalidOperationException("L'activité demandée est introuvable.");

            var resultat = await action(new InscriptionTransaction(context, activite));

            await context.SaveChangesAsync();
            await transaction.CommitAsync();
            return resultat;
        });
    }
}

public sealed class InscriptionTransaction
{
    private readonly EngagementCitoyenDbContext _context;

    internal InscriptionTransaction(EngagementCitoyenDbContext context, Activite activite)
    {
        _context = context;
        Activite = activite;
    }

    // L'activité verrouillée
    public Activite Activite { get; }

    public Task<Citoyen?> ObtenirCitoyenParCourrielAsync(string courriel) =>
        _context.Citoyens.FirstOrDefaultAsync(c => c.Courriel == courriel);

    public void AjouterCitoyen(Citoyen citoyen) =>
        _context.Citoyens.Add(citoyen);

    public Task<Inscription?> ObtenirInscriptionAsync(uint idCitoyen) =>
        _context.Inscriptions.FirstOrDefaultAsync(i =>
            i.IdCitoyen == idCitoyen &&
            i.IdActivite == Activite.IdActivite);

    // Inscription de l'activité verrouillée, avec son citoyen
    public Task<Inscription?> ObtenirParTokenAsync(string token) =>
        _context.Inscriptions
            .Include(i => i.IdCitoyenNavigation)
            .FirstOrDefaultAsync(i =>
                i.TokenDesinscription == token &&
                i.IdActivite == Activite.IdActivite);

    public void AjouterInscription(Inscription inscription) =>
        _context.Inscriptions.Add(inscription);

    // Une place est prise par une inscription confirmée ou une réservation de 15 minutes
    public Task<int> CompterPlacesPrisesAsync() =>
        _context.Inscriptions.CountAsync(i =>
            i.IdActivite == Activite.IdActivite &&
            (i.Statut == StatutInscription.Confirmee ||
             i.Statut == StatutInscription.EnAttente));

    public Task<List<Inscription>> ObtenirReservationsExpireesAsync(DateTime maintenant) =>
        _context.Inscriptions
            .Where(i =>
                i.IdActivite == Activite.IdActivite &&
                (i.Statut == StatutInscription.EnAttente ||
                 i.Statut == StatutInscription.FileNonConfirmee) &&
                i.DateExpiration < maintenant)
            .ToListAsync();

    // Les plus anciens de la file d'attente
    public Task<List<Inscription>> ObtenirProchainsFileAttenteAsync(int nombre, DateTime maintenant) =>
        _context.Inscriptions
            .Include(i => i.IdCitoyenNavigation)
            .Where(i =>
                i.IdActivite == Activite.IdActivite &&
                (i.Statut == StatutInscription.FileAttente ||
                 (i.Statut == StatutInscription.FileNonConfirmee &&
                  i.DateExpiration > maintenant)))
            .OrderBy(i => i.DateInscription)
            .ThenBy(i => i.IdInscription)
            .Take(nombre)
            .ToListAsync();

    public Task SauvegarderAsync() => _context.SaveChangesAsync();
}
