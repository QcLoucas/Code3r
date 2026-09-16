using Mailjet.Client;
using Mailjet.Client.Resources;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;

namespace Portail3R.Services;

public sealed class MailjetOptions
{
    public string PublicKey { get; set; } = "";
    public string PrivateKey { get; set; } = "";
    public string FromEmail { get; set; } = "";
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
}