namespace Portail3R.Data.Entities;

public partial class ImageActivite
{
    public uint IdImageActivite { get; set; }

    public uint IdActivite { get; set; }

    public string NomFichier { get; set; } = null!;

    public bool EstPrincipale { get; set; }

    public DateTime DateAjout { get; set; }

    public virtual Activite IdActiviteNavigation { get; set; } = null!;
}
