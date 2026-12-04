using Mailjet.Client;
using Mailjet.Client.Resources;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using System.Globalization;
using System.Net;
using Portail3R.Data;

namespace Portail3R.Services;

public sealed class MailjetOptions
{
    public string PublicKey { get; set; } = "";
    public string PrivateKey { get; set; } = "";
    public string FromEmail { get; set; } = "inscription@code-3r.ca";
    public string FromName { get; set; } = "Portail 3R";
    public string PublicBaseUrl { get; set; } = "http://localhost:5052";
}

public sealed class MailjetEmailService(IOptions<MailjetOptions> options)
{
    private readonly MailjetOptions options = options.Value;

    public async Task SendTestEmailAsync(string recipientEmail)
    {
        if (string.IsNullOrWhiteSpace(options.PublicKey) ||
            string.IsNullOrWhiteSpace(options.PrivateKey) ||
            string.IsNullOrWhiteSpace(options.FromEmail))
        {
            throw new InvalidOperationException(
                "La configuration Mailjet est incomplete. Les cles et l'adresse d'expediteur doivent etre configurees.");
        }

        var client = new MailjetClient(options.PublicKey, options.PrivateKey);
        var request = new MailjetRequest
        {
            Resource = Send.Resource
        }
        .Property(Send.FromEmail, options.FromEmail)
        .Property(Send.FromName, options.FromName)
        .Property(Send.Subject, "Courriel de test - Portail 3R")
        .Property(Send.TextPart, "Ceci est un courriel de test envoye depuis le Portail 3R.")
        .Property(Send.HtmlPart, "<h3>Courriel de test</h3><p>Ceci est un courriel de test envoye depuis le Portail 3R.</p>")
        .Property(Send.Recipients, new JArray
        {
            new JObject
            {
                ["Email"] = recipientEmail
            }
        });

        var response = await client.PostAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Mailjet a refuse l'envoi ({response.StatusCode}): {response.GetErrorInfo()}");
        }
    }

    public async Task SendRegistrationEmailAsync(RegistrationResult registration, bool depuisFileAttente = false)
    {
        var intro = depuisFileAttente
            ? "Bonne nouvelle! Une place s'est libérée et vous êtes maintenant inscrit à l'activité"
            : "Ceci est un courriel de la ville de Trois-Rivières pour confirmer votre inscription à l'activité";
        var culture = CultureInfo.GetCultureInfo("fr-CA");
        var date = registration.ActivityStart.ToString("dddd d MMMM yyyy", culture);
        var heure = $"{registration.ActivityStart:HH\\:mm} à {registration.ActivityEnd:HH\\:mm}";
        var description = registration.ActivityDescription ?? "Aucune description";
        var unsubscribeUrl =
            $"{options.PublicBaseUrl.TrimEnd('/')}/unsubscribe/{Uri.EscapeDataString(registration.InscriptionToken)}";
        var mapsUrl = $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(registration.ActivityLocation)}";
        const string surveyUrl = "https://forms.gle/VQUvjmesgxgf9PeD6";
        const string surveyLabel = "La ville veut votre avis: formulaire de satisfaction";
        var calendarUrl =
            $"{options.PublicBaseUrl.TrimEnd('/')}/calendrier/{Uri.EscapeDataString(registration.InscriptionToken)}.ics";

        await SendEmailAsync(
            registration.RecipientEmail,
            $"Confirmation d'inscription - {registration.ActivityName}",
            $"Bonjour,\n\n" +
            $"{intro}: {registration.ActivityName}.\n\n" +
            $"Voici les détails de l'activité:\n" +
            $"Description : {description}\nDate : {date}\nHeure : {heure}\n\n" +
            $"Pour se rendre à l'activité : {mapsUrl}\n\n" +
            $"Si vous changez d'avis, vous pouvez vous désinscrire Sans frais en visitant le lien suivant : {unsubscribeUrl}\n\n" +
            $"{surveyLabel} : {surveyUrl}",
            $"<p>Bonjour,</p>" +
            $"<p>{intro}: " +
            $"<strong>{WebUtility.HtmlEncode(registration.ActivityName)}</strong>.</p>" +
            $"<p>Voici les détails de l'activité:</p>" +
            $"<strong>Date :</strong> {WebUtility.HtmlEncode(date)}<br>" +
            $"<strong>Heure :</strong> {WebUtility.HtmlEncode(heure)}</p>" +
            $"<p><strong>Description :</strong> {WebUtility.HtmlEncode(description)}<br>" +
            $"<p>Pour se rendre à l'activité : <a href=\"{WebUtility.HtmlEncode(mapsUrl)}\">{WebUtility.HtmlEncode(registration.ActivityLocation)}</a></p>" +
            $"<p><a href=\"{WebUtility.HtmlEncode(calendarUrl)}\" style=\"display:inline-block;background-color:#198754;color:#ffffff;padding:12px 20px;text-decoration:none;border-radius:4px;\">Ajouter au calendrier</a></p>" +
            $"<p>Si vous changez d'avis, vous pouvez cliquer sur le bouton ci-dessous pour vous désinscrire <strong>Sans frais</strong> :</p>" +
            $"<p><a href=\"{WebUtility.HtmlEncode(unsubscribeUrl)}\" style=\"display:inline-block;background-color:#0d6efd;color:#ffffff;padding:12px 20px;text-decoration:none;border-radius:4px;\">Se désinscrire</a></p>" +
            $"<p><a href=\"{WebUtility.HtmlEncode(surveyUrl)}\" style=\"display:inline-block;background-color:#0d6efd;color:#ffffff;padding:12px 20px;text-decoration:none;border-radius:4px;\">{WebUtility.HtmlEncode(surveyLabel)}</a></p>");
    }

    // Courriel envoyé juste après le formulaire : contient le lien de confirmation.
    public async Task SendConfirmationRequestEmailAsync(RegistrationResult registration)
    {
        var confirmUrl =
            $"{options.PublicBaseUrl.TrimEnd('/')}/confirmer/{Uri.EscapeDataString(registration.InscriptionToken)}";
        var heureLimite = registration.DateExpiration?.ToString("HH'h'mm") ?? "";

        var explication = registration.Statut == StatutInscription.FileNonConfirmee
            ? $"L'activité {registration.ActivityName} est complète. Confirmez votre courriel avant {heureLimite} " +
              "pour entrer dans la liste d'attente. Si une place se libère, vous serez inscrit automatiquement et averti par courriel."
            : $"Une place vous est réservée pour l'activité {registration.ActivityName} jusqu'à {heureLimite}. " +
              "Sans confirmation avant cette heure, la place sera libérée.";

        await SendEmailAsync(
            registration.RecipientEmail,
            $"Confirmez votre courriel - {registration.ActivityName}",
            $"Bonjour,\n\n{explication}\n\nPour confirmer : {confirmUrl}",
            $"<p>Bonjour,</p><p>{WebUtility.HtmlEncode(explication)}</p>" +
            $"<p><a href=\"{WebUtility.HtmlEncode(confirmUrl)}\" style=\"display:inline-block;background-color:#198754;color:#ffffff;padding:12px 20px;text-decoration:none;border-radius:4px;\">Confirmer</a></p>");
    }

    // Courriel envoyé quand la personne entre dans la liste d'attente.
    public async Task SendWaitlistEmailAsync(RegistrationResult registration)
    {
        var unsubscribeUrl =
            $"{options.PublicBaseUrl.TrimEnd('/')}/unsubscribe/{Uri.EscapeDataString(registration.InscriptionToken)}";
        var explication =
            $"Vous êtes sur la liste d'attente de l'activité {registration.ActivityName}. " +
            "Si une place se libère, vous serez inscrit automatiquement et averti par courriel.";

        await SendEmailAsync(
            registration.RecipientEmail,
            $"Liste d'attente - {registration.ActivityName}",
            $"Bonjour,\n\n{explication}\n\nPour quitter la liste d'attente : {unsubscribeUrl}",
            $"<p>Bonjour,</p><p>{WebUtility.HtmlEncode(explication)}</p>" +
            $"<p><a href=\"{WebUtility.HtmlEncode(unsubscribeUrl)}\">Quitter la liste d'attente</a></p>");
    }

    public static string CreateCalendarContent(RegistrationResult registration)
    {
        var start = ToUtc(registration.ActivityStart);
        var end = ToUtc(registration.ActivityEnd);
        var calendarContent =
            "BEGIN:VCALENDAR\r\n" +
            "VERSION:2.0\r\n" +
            "PRODID:-//Portail 3R//Activites//FR\r\n" +
            "BEGIN:VEVENT\r\n" +
            $"UID:{registration.InscriptionToken}@portail3r\r\n" +
            $"DTSTAMP:{DateTime.UtcNow:yyyyMMdd'T'HHmmss'Z'}\r\n" +
            $"DTSTART:{start:yyyyMMdd'T'HHmmss'Z'}\r\n" +
            $"DTEND:{end:yyyyMMdd'T'HHmmss'Z'}\r\n" +
            $"SUMMARY:{EscapeCalendarText(registration.ActivityName)}\r\n" +
            $"DESCRIPTION:{EscapeCalendarText(registration.ActivityDescription ?? "Aucune description")}\r\n" +
            $"LOCATION:{EscapeCalendarText(registration.ActivityLocation)}\r\n" +
            "END:VEVENT\r\n" +
            "END:VCALENDAR\r\n";

        return calendarContent;
    }

    private static DateTime ToUtc(DateTime dateTime)
    {
        var localDateTime = DateTime.SpecifyKind(dateTime, DateTimeKind.Local);
        return localDateTime.ToUniversalTime();
    }

    private static string EscapeCalendarText(string value) =>
        value.Replace("\\", "\\\\")
            .Replace(";", "\\;")
            .Replace(",", "\\,")
            .Replace("\r\n", "\\n")
            .Replace("\r", "\\n")
            .Replace("\n", "\\n");

    private async Task SendEmailAsync(
        string recipientEmail,
        string subject,
        string textPart,
        string htmlPart)
    {
        if (string.IsNullOrWhiteSpace(options.PublicKey) ||
            string.IsNullOrWhiteSpace(options.PrivateKey) ||
            string.IsNullOrWhiteSpace(options.FromEmail))
        {
            throw new InvalidOperationException(
                "La configuration Mailjet est incomplete. Les cles et l'adresse d'expediteur doivent etre configurees.");
        }

        var client = new MailjetClient(options.PublicKey, options.PrivateKey);
        var request = new MailjetRequest
        {
            Resource = Send.Resource
        }
        .Property(Send.FromEmail, options.FromEmail)
        .Property(Send.FromName, options.FromName)
        .Property(Send.Subject, subject)
        .Property(Send.TextPart, textPart)
        .Property(Send.HtmlPart, htmlPart)
        .Property(Send.Recipients, new JArray
        {
            new JObject
            {
                ["Email"] = recipientEmail
            }
        });

        var response = await client.PostAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"Mailjet a refuse l'envoi ({response.StatusCode}): {response.GetErrorInfo()}");
        }
    }
}
