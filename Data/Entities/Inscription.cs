using System;
using System.Collections.Generic;

namespace Portail3R.Data.Entities;

public partial class Inscription
{
    public uint IdInscription { get; set; }

    public uint IdCitoyen { get; set; }

    public uint IdActivite { get; set; }

    public string TokenDesinscription { get; set; } = null!;

    public DateTime DateInscription { get; set; }

    public DateTime? DateExpiration { get; set; }

    public string Statut { get; set; } = null!;

    public DateTime? DateAnnulation { get; set; }

    public DateTime DateModification { get; set; }

    public virtual Consentement? Consentement { get; set; }

    public virtual Activite IdActiviteNavigation { get; set; } = null!;

    public virtual Citoyen IdCitoyenNavigation { get; set; } = null!;
}
