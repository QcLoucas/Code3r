using Microsoft.EntityFrameworkCore;
using Portail3R.Data.Entities;

namespace Portail3R.Data;

public sealed class LogRepository(
    IDbContextFactory<EngagementCitoyenDbContext> contextFactory)
{
    public async Task AjouterAsync(Log log)
    {
        await using var context =
            await contextFactory.CreateDbContextAsync();

        context.Logs.Add(log);
        await context.SaveChangesAsync();
    }

    public async Task<List<Log>> ObtenirTousAsync()
    {
        await using var context =
            await contextFactory.CreateDbContextAsync();

        return await context.Logs
            .AsNoTracking()
            .OrderByDescending(log => log.DateChangement)
            .ToListAsync();
    }
}
