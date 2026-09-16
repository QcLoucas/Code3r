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
}