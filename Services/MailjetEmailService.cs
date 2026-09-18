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

    public async Task SendRegistrationEmailAsync(RegistrationResult registration)
    {
        var culture = CultureInfo.GetCultureInfo("fr-CA");
        var date = registration.ActivityStart.ToString("dddd d MMMM yyyy", culture);
        var heure = $"{registration.ActivityStart:HH\\:mm} à {registration.ActivityEnd:HH\\:mm}";
        var description = registration.ActivityDescription ?? "Aucune description";

        await SendEmailAsync(
            registration.RecipientEmail,
            $"Confirmation d'inscription - {registration.ActivityName}",
            $"Votre inscription à l'activité {registration.ActivityName} est confirmée.\n\n" +
            $"Description : {description}\nDate : {date}\nHeure : {heure}\nLieu : {registration.ActivityLocation}",
            $"<h2>Inscription confirmée</h2>" +
            $"<p>Votre inscription à l'activité <strong>{WebUtility.HtmlEncode(registration.ActivityName)}</strong> est confirmée.</p>" +
            $"<p><strong>Description :</strong> {WebUtility.HtmlEncode(description)}<br>" +
            $"<strong>Date :</strong> {WebUtility.HtmlEncode(date)}<br>" +
            $"<strong>Heure :</strong> {WebUtility.HtmlEncode(heure)}<br>" +
            $"<strong>Lieu :</strong> {WebUtility.HtmlEncode(registration.ActivityLocation)}</p>");
    }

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