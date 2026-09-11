using Microsoft.EntityFrameworkCore;
using Portail3R.Data.Entities;

namespace Portail3R.Data;

public class AdministrateurRepository
{
    private readonly IDbContextFactory<EngagementCitoyenDbContext> _contextFactory;

    public AdministrateurRepository(
        IDbContextFactory<EngagementCitoyenDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<Administrateur?> ObtenirParCourrielAsync(string courriel)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        return await context.Administrateurs
            .FirstOrDefaultAsync(a =>
                a.Courriel == courriel &&
                a.EstActif == true);
    }
}