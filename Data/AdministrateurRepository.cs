using Microsoft.EntityFrameworkCore;
using Portail3R.Data.Entities;
using Microsoft.AspNetCore.Identity;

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

    public async Task<Administrateur?> AuthentifierAdministrateurAsync(
    string courriel,
    string motDePasse)
    {
    await using var context = await _contextFactory.CreateDbContextAsync();

    var administrateur = await context.Administrateurs
        .FirstOrDefaultAsync(a =>
            a.Courriel == courriel &&
            a.EstActif == true &&
            a.Role == "administrateur");

    if (administrateur is null)
        return null;

    var hasher = new PasswordHasher<Administrateur>();
    var resultat = hasher.VerifyHashedPassword(
        administrateur,
        administrateur.MotDePasseHash,
        motDePasse);

    return resultat == PasswordVerificationResult.Failed
        ? null
        : administrateur;
    }
}

