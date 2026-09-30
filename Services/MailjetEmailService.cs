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
        var unsubscribeUrl = $"http://localhost:5052/unsubscribe/{registration.InscriptionToken}";
        var mapsUrl = $"https://www.google.com/maps/search/?api=1&query={Uri.EscapeDataString(registration.ActivityLocation)}";

        await SendEmailAsync(
            registration.RecipientEmail,
            $"Confirmation d'inscription - {registration.ActivityName}",
            $"Bonjour,\n\n" +
            $"Ceci est un courriel de la ville de Trois-Rivières pour confirmer votre inscription à l'activité: {registration.ActivityName}.\n\n" +
            $"Voici les détails de l'activité:\n" +
            $"Description : {description}\nDate : {date}\nHeure : {heure}\n\n" +
            $"Pour se rendre à l'activité : {mapsUrl}\n\n" +
            $"Si vous changez d'avis, vous pouvez vous désinscrire Sans frais en visitant le lien suivant : {unsubscribeUrl}",
            $"<p>Bonjour,</p>" +
            $"<p>Ceci est un courriel de la ville de Trois-Rivières pour confirmer votre inscription à l'activité: " +
            $"<strong>{WebUtility.HtmlEncode(registration.ActivityName)}</strong>.</p>" +
            $"<p>Voici les détails de l'activité:</p>" +
            $"<strong>Date :</strong> {WebUtility.HtmlEncode(date)}<br>" +
            $"<strong>Heure :</strong> {WebUtility.HtmlEncode(heure)}</p>" +
            $"<p><strong>Description :</strong> {WebUtility.HtmlEncode(description)}<br>" +
            $"<p>Pour se rendre à l'activité : <a href=\"{WebUtility.HtmlEncode(mapsUrl)}\">{WebUtility.HtmlEncode(registration.ActivityLocation)}</a></p>" +
            $"<p>Si vous changez d'avis, vous pouvez cliquer sur le bouton ci-dessous pour vous désinscrire <strong>Sans frais</strong> :</p>" +
            $"<p><a href=\"{WebUtility.HtmlEncode(unsubscribeUrl)}\" style=\"display:inline-block;background-color:#0d6efd;color:#ffffff;padding:12px 20px;text-decoration:none;border-radius:4px;\">Se désinscrire</a></p>");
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