namespace Portail3R.Data;

public static class StatutInscription
{
    public const string EnAttente = "en_attente";
    public const string Confirmee = "confirmee";
    public const string FileNonConfirmee = "file_non_confirmee";
    public const string FileAttente = "file_attente";
    public const string Annulee = "annulee";
    public const string Expiree = "expiree";

    // Délai pour cliquer sur le lien reçu par courriel.
    public static readonly TimeSpan DelaiConfirmation = TimeSpan.FromMinutes(15);
}
