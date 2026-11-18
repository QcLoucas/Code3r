using Microsoft.EntityFrameworkCore;
using Portail3R.Data.Entities;
using Portail3R.Services;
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
    private const string MessageDelaiDepasse =
        "Le délai de 15 minutes est dépassé : votre place a été libérée. Vous pouvez refaire l'inscription.";

    private readonly IDbContextFactory<EngagementCitoyenDbContext> _contextFactory;
    private readonly MailjetEmailService _courriels;
    private readonly PlacesNotifier _notifier;
    private readonly ILogger<InscriptionRepository> _logger;

    public InscriptionRepository(
        IDbContextFactory<EngagementCitoyenDbContext> contextFactory,
        MailjetEmailService courriels,
        PlacesNotifier notifier,
        ILogger<InscriptionRepository> logger)
    {
        _contextFactory = contextFactory;
        _courriels = courriels;
        _notifier = notifier;
        _logger = logger;
    }

    // Ce qu'une opération a produit : le message à afficher et les courriels à envoyer.
    private sealed record Operation(
        string Message,
        List<RegistrationResult> Promus,
        RegistrationResult? Confirme = null,
        RegistrationResult? EnFile = null);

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

    // Formulaire rempli : réserve une place 15 minutes, ou place la personne en file.
    public async Task<RegistrationResult> InscrireCitoyenAsync(
        uint idActivite,
        string prenom,
        string nom,
        string courriel)
    {
        courriel = courriel.Trim().ToLowerInvariant();

        var resultat = await ExecuterAvecVerrouAsync(idActivite, async (context, activite) =>
        {
            if (activite.Statut != "ouverte" ||
                StatutInscription.InscriptionsFermees(activite.DateHeureDebut))
            {
                throw new InvalidOperationException("Les inscriptions à cette activité sont fermées.");
            }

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

            // Une inscription active existe déjà : on ne change rien.
            if (inscription is not null &&
                inscription.Statut != StatutInscription.Annulee &&
                inscription.Statut != StatutInscription.Expiree)
            {
                var dejaActif = inscription.Statut switch
                {
                    StatutInscription.Confirmee => "Vous êtes déjà inscrit à cette activité!",
                    StatutInscription.FileAttente => "Vous êtes déjà sur la liste d'attente de cette activité.",
                    _ => "Une demande est déjà en cours pour ce courriel. Le lien de confirmation vous a été renvoyé."
                };

                return CreerResultat(false, inscription, citoyen, activite, dejaActif);
            }

            // Le verrou garantit que personne d'autre ne compte en même temps.
            var placesPrises = await CompterPlacesPrisesAsync(context, idActivite);
            var placeDisponible = placesPrises < (int)activite.NombrePlaces;
            var maintenant = DateTime.Now;

            if (inscription is null)
            {
                inscription = new Inscription
                {
                    IdCitoyen = citoyen.IdCitoyen,
                    IdActivite = idActivite,
                    TokenDesinscription = CreateUnsubscribeToken()
                };
                context.Inscriptions.Add(inscription);
            }

            inscription.Statut = placeDisponible
                ? StatutInscription.EnAttente
                : StatutInscription.FileNonConfirmee;
            inscription.DateInscription = maintenant;
            inscription.DateExpiration = maintenant + StatutInscription.DelaiConfirmation;
            inscription.DateAnnulation = null;

            var message = placeDisponible
                ? $"Votre place est réservée jusqu'à {inscription.DateExpiration:HH'h'mm}. " +
                  "Cliquez sur le lien reçu par courriel pour la confirmer, sinon elle sera libérée."
                : "L'activité est complète. Cliquez sur le lien reçu par courriel dans les 15 minutes " +
                  "pour entrer dans la liste d'attente.";

            return CreerResultat(true, inscription, citoyen, activite, message);
        });

        _notifier.Notifier(idActivite);
        return resultat;
    }

    // Clic sur le lien de confirmation reçu par courriel.
    public async Task<string> ConfirmerAsync(string token)
    {
        var idActivite = await TrouverActiviteAsync(token);
        if (idActivite is null)
        {
            return "Ce lien de confirmation est invalide.";
        }

        var operation = await ExecuterAvecVerrouAsync(idActivite.Value, async (context, activite) =>
        {
            var inscription = await context.Inscriptions
                .Include(i => i.IdCitoyenNavigation)
                .FirstAsync(i => i.TokenDesinscription == token);
            var citoyen = inscription.IdCitoyenNavigation;
            var maintenant = DateTime.Now;

            switch (inscription.Statut)
            {
                case StatutInscription.Confirmee:
                    return new Operation("Votre inscription est déjà confirmée.", []);
                case StatutInscription.FileAttente:
                    return new Operation("Vous êtes déjà sur la liste d'attente.", []);
                case StatutInscription.Annulee:
                    return new Operation("Cette inscription a été annulée.", []);
                case StatutInscription.Expiree:
                    return new Operation(MessageDelaiDepasse, []);
            }

            // Ici, le statut est EnAttente ou FileNonConfirmee.
            if (inscription.DateExpiration < maintenant)
            {
                inscription.Statut = StatutInscription.Expiree;
                inscription.DateAnnulation = maintenant;

                return new Operation(
                    MessageDelaiDepasse,
                    await PromouvoirAsync(context, activite));
            }

            if (inscription.Statut == StatutInscription.EnAttente)
            {
                inscription.Statut = StatutInscription.Confirmee;

                return new Operation(
                    "Votre inscription est confirmée! Un courriel avec les détails vous a été envoyé.",
                    [],
                    Confirme: CreerResultat(true, inscription, citoyen, activite, ""));
            }

            // FileNonConfirmee : le courriel est maintenant vérifié.
            inscription.Statut = StatutInscription.FileAttente;
            var promus = await PromouvoirAsync(context, activite);

            // Si une place était libre, la promotion vient de l'inscrire.
            if (inscription.Statut == StatutInscription.Confirmee)
            {
                return new Operation(
                    "Une place s'est libérée : vous êtes inscrit! Un courriel avec les détails vous a été envoyé.",
                    promus);
            }

            return new Operation(
                "Vous êtes sur la liste d'attente. Si une place se libère, vous serez inscrit automatiquement.",
                promus,
                EnFile: CreerResultat(true, inscription, citoyen, activite, ""));
        });

        await TerminerAsync(idActivite.Value, operation);
        return operation.Message;
    }

    public async Task<string> DesinscrireAsync(string tokenDesinscription)
    {
        var idActivite = await TrouverActiviteAsync(tokenDesinscription);
        if (idActivite is null)
        {
            return "Introuvable!";
        }

        var operation = await ExecuterAvecVerrouAsync(idActivite.Value, async (context, activite) =>
        {
            var inscription = await context.Inscriptions
                .FirstAsync(i => i.TokenDesinscription == tokenDesinscription);

            if (inscription.Statut is StatutInscription.Annulee or StatutInscription.Expiree)
            {
                return new Operation("Cette inscription est déjà annulée!", []);
            }

            var etaitEnFile = inscription.Statut is
                StatutInscription.FileAttente or StatutInscription.FileNonConfirmee;

            inscription.Statut = StatutInscription.Annulee;
            inscription.DateAnnulation = DateTime.Now;

            // La place libérée va au premier de la file.
            return new Operation(
                etaitEnFile
                    ? "Vous avez été retiré de la liste d'attente."
                    : "Vous êtes désinscrit de cette activité!",
                await PromouvoirAsync(context, activite));
        });

        await TerminerAsync(idActivite.Value, operation);
        return operation.Message;
    }

    // Appelée toutes les 30 secondes par ExpirationReservationsService.
    public async Task ExpirerReservationsAsync()
    {
        var maintenant = DateTime.Now;
        List<uint> activites;

        await using (var lecture = await _contextFactory.CreateDbContextAsync())
        {
            activites = await lecture.Inscriptions
                .Where(i =>
                    (i.Statut == StatutInscription.EnAttente ||
                     i.Statut == StatutInscription.FileNonConfirmee) &&
                    i.DateExpiration < maintenant)
                .Select(i => i.IdActivite)
                .Distinct()
                .ToListAsync();
        }

        foreach (var idActivite in activites)
        {
            var operation = await ExecuterAvecVerrouAsync(idActivite, async (context, activite) =>
            {
                var enRetard = await context.Inscriptions
                    .Where(i =>
                        i.IdActivite == idActivite &&
                        (i.Statut == StatutInscription.EnAttente ||
                         i.Statut == StatutInscription.FileNonConfirmee) &&
                        i.DateExpiration < maintenant)
                    .ToListAsync();

                foreach (var inscription in enRetard)
                {
                    inscription.Statut = StatutInscription.Expiree;
                    inscription.DateAnnulation = maintenant;
                }

                return new Operation("", await PromouvoirAsync(context, activite));
            });

            await TerminerAsync(idActivite, operation);
        }
    }

    // À appeler quand l'admin augmente le nombre de places.
    public async Task PromouvoirFileAttenteAsync(uint idActivite)
    {
        var operation = await ExecuterAvecVerrouAsync(idActivite, async (context, activite) =>
            new Operation("", await PromouvoirAsync(context, activite)));

        await TerminerAsync(idActivite, operation);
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

    // ---------- Méthodes internes ----------

    // Ouvre une transaction et verrouille la ligne de l'activité. Tant que la
    // transaction n'est pas terminée, toute autre opération sur la même
    // activité attend son tour : c'est ce qui règle la course à la dernière place.
    private async Task<T> ExecuterAvecVerrouAsync<T>(
        uint idActivite,
        Func<EngagementCitoyenDbContext, Activite, Task<T>> action)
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

            var resultat = await action(context, activite);

            await context.SaveChangesAsync();
            await transaction.CommitAsync();
            return resultat;
        });
    }

    // Donne les places libres aux plus anciens de la file. À appeler seulement
    // à l'intérieur de ExecuterAvecVerrouAsync.
    private static async Task<List<RegistrationResult>> PromouvoirAsync(
        EngagementCitoyenDbContext context,
        Activite activite)
    {
        var promus = new List<RegistrationResult>();
        var maintenant = DateTime.Now;

        if (activite.Statut != "ouverte" || activite.DateHeureDebut <= maintenant)
        {
            return promus;
        }

        // Enregistre d'abord les changements en cours pour que le compte soit juste.
        await context.SaveChangesAsync();

        var placesLibres = (int)activite.NombrePlaces
            - await CompterPlacesPrisesAsync(context, activite.IdActivite);

        if (placesLibres <= 0)
        {
            return promus;
        }

        var suivants = await context.Inscriptions
            .Include(i => i.IdCitoyenNavigation)
            .Where(i =>
                i.IdActivite == activite.IdActivite &&
                (i.Statut == StatutInscription.FileAttente ||
                 (i.Statut == StatutInscription.FileNonConfirmee &&
                  i.DateExpiration > maintenant)))
            .OrderBy(i => i.DateInscription)
            .ThenBy(i => i.IdInscription)
            .Take(placesLibres)
            .ToListAsync();

        foreach (var suivant in suivants)
        {
            if (suivant.Statut == StatutInscription.FileAttente)
            {
                // Courriel déjà vérifié : inscription automatique + courriel de bonne nouvelle.
                suivant.Statut = StatutInscription.Confirmee;
                promus.Add(CreerResultat(
                    true, suivant, suivant.IdCitoyenNavigation, activite, ""));
            }
            else
            {
                // Courriel pas encore vérifié : la place lui est retenue jusqu'à
                // la fin de son délai de 15 minutes (il a déjà le lien).
                suivant.Statut = StatutInscription.EnAttente;
            }
        }

        return promus;
    }

    private static Task<int> CompterPlacesPrisesAsync(
        EngagementCitoyenDbContext context,
        uint idActivite) =>
        context.Inscriptions.CountAsync(i =>
            i.IdActivite == idActivite &&
            (i.Statut == StatutInscription.Confirmee ||
             i.Statut == StatutInscription.EnAttente));

    private async Task<uint?> TrouverActiviteAsync(string token)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();

        return await context.Inscriptions
            .Where(i => i.TokenDesinscription == token)
            .Select(i => (uint?)i.IdActivite)
            .FirstOrDefaultAsync();
    }

    // Après la transaction : avertit les pages ouvertes et envoie les courriels.
    private async Task TerminerAsync(uint idActivite, Operation operation)
    {
        _notifier.Notifier(idActivite);

        if (operation.Confirme is not null)
        {
            await EnvoyerAsync(() => _courriels.SendRegistrationEmailAsync(operation.Confirme));
        }

        if (operation.EnFile is not null)
        {
            await EnvoyerAsync(() => _courriels.SendWaitlistEmailAsync(operation.EnFile));
        }

        foreach (var promu in operation.Promus)
        {
            await EnvoyerAsync(() =>
                _courriels.SendRegistrationEmailAsync(promu, depuisFileAttente: true));
        }
    }

    private async Task EnvoyerAsync(Func<Task> envoi)
    {
        try
        {
            await envoi();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Un courriel d'inscription n'a pas pu être envoyé.");
        }
    }

    private static RegistrationResult CreerResultat(
        bool nouvelle,
        Inscription inscription,
        Citoyen citoyen,
        Activite activite,
        string message) =>
        new(
            nouvelle,
            inscription.TokenDesinscription,
            citoyen.Courriel,
            activite.Nom,
            activite.Description,
            activite.DateHeureDebut,
            activite.DateHeureFin,
            activite.Lieu,
            message)
        {
            Statut = inscription.Statut,
            DateExpiration = inscription.DateExpiration
        };

    private static string CreateUnsubscribeToken()
    {
        return Convert.ToHexString(RandomNumberGenerator.GetBytes(32))
            .ToLowerInvariant();
    }
}
