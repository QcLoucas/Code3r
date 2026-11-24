using Portail3R.Data.Entities;

namespace Portail3R.Helpers;

public static class ImageActiviteHelper
{
    public const string NomFichierLogo = "Logo-V3R-carre-2022.svg";

    public const string UrlLogo = "/images/" + NomFichierLogo;

    // URL d'un fichier dans wwwroot/images/activite, ou le logo s'il n'y a pas de fichier.
    public static string Url(string? nomFichier) =>
        string.IsNullOrWhiteSpace(nomFichier)
            ? UrlLogo
            : $"/images/activite/{nomFichier}";

    public static string Url(ImageActivite? image) => Url(image?.NomFichier);

    public static string UrlPrincipale(Activite activite) =>
        Url(activite.Images.FirstOrDefault(image => image.EstPrincipale));
}
