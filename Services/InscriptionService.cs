using System.Security.Cryptography;
using Portail3R.Data;
using Portail3R.Data.Entities;

namespace Portail3R.Services;

public class InscriptionService
{
    private const string MessageDelaiDepasse =
        "Délai dépassé : votre place a été libérée. Vous pouvez refaire l'inscription.";

    private readonly InscriptionRepository _repository;
    private readonly MailjetEmailService _courriels;
    private readonly PlacesNotifier _notifier;
    private readonly ILogger<InscriptionService> _logger;

    public InscriptionService(
        InscriptionRepository repository,
        MailjetEmailService courriels,
        PlacesNotifier notifier,
        ILogger<InscriptionService> logger)
    {
        _repository = repository;
        _courriels = courriels;
        _notifier = notifier;
        _logger = logger;
    }

    private sealed record Operation(
        string Message,
        List<RegistrationResult> Promus,
        RegistrationResult? Confirme = null,
        RegistrationResult? EnFile = null);

    public Task<Inscription?> ObtenirInscriptionAsync(uint idCitoyen, uint idActivite) =>
        _repository.ObtenirInscriptionAsync(idCitoyen, idActivite);

    public Task<CalendarEventResult?> ObtenirEvenementCalendrierAsync(string tokenDesinscription) =>
        _repository.ObtenirEvenementCalendrierAsync(tokenDesinscription);

    // Formulaire rempli -> réserve une place un certain nombre de temps, ou place la personne en file d'attente
    public async Task<RegistrationResult> InscrireCitoyenAsync(
        uint idActivite,
        string prenom,
        string nom,
        string courriel)
    {
        courriel = courriel.Trim().ToLowerInvariant();

        var resultat = await _repository.ExecuterAvecVerrouAsync(idActivite, async donnees =>
        {
            var activite = donnees.Activite;

            // "complete" est mis par les triggers MySQL quand l'activité est pleine -> sans complete, la file d'attente est inaccessible
            if (activite.Statut is not ("ouverte" or "complete") || StatutInscription.InscriptionsFermees(activite.DateHeureDebut))
            {
                throw new InvalidOperationException("Les inscriptions à cette activité sont fermées.");
            }

            var citoyen = await donnees.ObtenirCitoyenParCourrielAsync(courriel);

            if (citoyen is null)
            {
                citoyen = new Citoyen
                {
                    Prenom = prenom.Trim(),
                    Nom = nom.Trim(),
                    Courriel = courriel
                };

                donnees.AjouterCitoyen(citoyen);
                await donnees.SauvegarderAsync(); // pour obtenir IdCitoyen
            }

            var inscription = await donnees.ObtenirInscriptionAsync(citoyen.IdCitoyen);

            // Une inscription active existe déjà -> on ne change rien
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

            // Le verrou garantit que personne d'autre ne compte en même temps
            var placesPrises = await donnees.CompterPlacesPrisesAsync();
            var placeDisponible = placesPrises < (int)activite.NombrePlaces;
            var maintenant = DateTime.Now;

            if (inscription is null)
            {
                inscription = new Inscription
                {
                    IdCitoyen = citoyen.IdCitoyen,
                    IdActivite = idActivite,
                    TokenDesinscription = CreerToken()
                };
                donnees.AjouterInscription(inscription);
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

    // Clic sur le lien de confirmation reçu par courriel
    public async Task<string> ConfirmerAsync(string token)
    {
        var idActivite = await _repository.ObtenirIdActiviteParTokenAsync(token);
        if (idActivite is null)
        {
            return "Ce lien de confirmation est invalide.";
        }

        var operation = await _repository.ExecuterAvecVerrouAsync(idActivite.Value, async donnees =>
        {
            var activite = donnees.Activite;
            var inscription = await donnees.ObtenirParTokenAsync(token);

            if (inscription is null)
            {
                return new Operation("Ce lien de confirmation est invalide.", []);
            }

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

            // Ici, le statut est EnAttente ou FileNonConfirmee
            if (inscription.DateExpiration < maintenant)
            {
                inscription.Statut = StatutInscription.Expiree;
                inscription.DateAnnulation = maintenant;

                return new Operation(MessageDelaiDepasse, await PromouvoirAsync(donnees));
            }

            if (inscription.Statut == StatutInscription.EnAttente)
            {
                inscription.Statut = StatutInscription.Confirmee;

                return new Operation(
                    "Votre inscription est confirmée! Un courriel avec les détails vous a été envoyé.",
                    [],
                    Confirme: CreerResultat(true, inscription, citoyen, activite, ""));
            }

            // FileNonConfirmee -> le courriel est maintenant vérifié
            inscription.Statut = StatutInscription.FileAttente;
            var promus = await PromouvoirAsync(donnees);

            // Si une place était libre, la promotion vient de l'inscrire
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
        var idActivite = await _repository.ObtenirIdActiviteParTokenAsync(tokenDesinscription);
        if (idActivite is null)
        {
            return "Introuvable!";
        }

        var operation = await _repository.ExecuterAvecVerrouAsync(idActivite.Value, async donnees =>
        {
            var inscription = await donnees.ObtenirParTokenAsync(tokenDesinscription);

            if (inscription is null)
            {
                return new Operation("Introuvable!", []);
            }

            if (inscription.Statut is StatutInscription.Annulee or StatutInscription.Expiree)
            {
                return new Operation("Cette inscription est déjà annulée!", []);
            }

            var etaitEnFile = inscription.Statut is
                StatutInscription.FileAttente or StatutInscription.FileNonConfirmee;

            inscription.Statut = StatutInscription.Annulee;
            inscription.DateAnnulation = DateTime.Now;

            // La place libérée va au premier de la file
            return new Operation(
                etaitEnFile
                    ? "Vous avez été retiré de la liste d'attente."
                    : "Vous êtes désinscrit de cette activité!",
                await PromouvoirAsync(donnees));
        });

        await TerminerAsync(idActivite.Value, operation);
        return operation.Message;
    }

    // Appelée toutes les 30 secondes par ExpirationReservationsService
    public async Task ExpirerReservationsAsync()
    {
        var maintenant = DateTime.Now;
        var activites = await _repository.ObtenirActivitesAvecReservationsExpireesAsync(maintenant);

        foreach (var idActivite in activites)
        {
            var operation = await _repository.ExecuterAvecVerrouAsync(idActivite, async donnees =>
            {
                foreach (var inscription in await donnees.ObtenirReservationsExpireesAsync(maintenant))
                {
                    inscription.Statut = StatutInscription.Expiree;
                    inscription.DateAnnulation = maintenant;
                }

                return new Operation("", await PromouvoirAsync(donnees));
            });

            await TerminerAsync(idActivite, operation);
        }
    }

    // À appeler quand l'admin augmente le nombre de places
    public async Task PromouvoirFileAttenteAsync(uint idActivite)
    {
        var operation = await _repository.ExecuterAvecVerrouAsync(idActivite, async donnees =>
            new Operation("", await PromouvoirAsync(donnees)));

        await TerminerAsync(idActivite, operation);
    }


    // ============== MÉTHODES INTERNES ==============

    // Donne les places libres aux plus anciens de la file. À appeler seulement à l'intérieur de ExecuterAvecVerrouAsync
    private static async Task<List<RegistrationResult>> PromouvoirAsync(InscriptionTransaction donnees)
    {
        var activite = donnees.Activite;
        var promus = new List<RegistrationResult>();
        var maintenant = DateTime.Now;

        // statut "complete" est mis par les triggers MySQL quand l'activité est pleine -> la file d'attente doit rester accessible.
        if (activite.Statut is not ("ouverte" or "complete") || activite.DateHeureDebut <= maintenant)
        {
            return promus;
        }

        // Enregistre d'abord les changements en cours pour que le compte soit juste
        await donnees.SauvegarderAsync();

        var placesLibres = (int)activite.NombrePlaces - await donnees.CompterPlacesPrisesAsync();

        if (placesLibres <= 0)
        {
            return promus;
        }

        foreach (var suivant in await donnees.ObtenirProchainsFileAttenteAsync(placesLibres, maintenant))
        {
            if (suivant.Statut == StatutInscription.FileAttente)
            {
                // Courriel déjà vérifié -> inscription automatique + courriel de bonne nouvelle
                suivant.Statut = StatutInscription.Confirmee;
                promus.Add(CreerResultat(true, suivant, suivant.IdCitoyenNavigation, activite, ""));
            }
            else
            {
                // Courriel pas encore vérifié -> la place lui est retenue jusqu'à la fin du délai
                suivant.Statut = StatutInscription.EnAttente;
            }
        }

        return promus;
    }

    // Après la transaction -> avertit les pages ouvertes et envoie les courriels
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

    private static string CreerToken() =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(32)).ToLowerInvariant();
}
