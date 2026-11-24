using System;
using System.Collections.Generic;

namespace Portail3R.Data.Entities;

public partial class Activite
{
    public uint IdActivite { get; set; }

    public string Nom { get; set; } = null!;

    public string? Description { get; set; }

    public DateTime DateHeureDebut { get; set; }

    public DateTime DateHeureFin { get; set; }

    public string Lieu { get; set; } = null!;

    public string? Coordonnees { get; set; }

    public uint NombrePlaces { get; set; }

    public string Statut { get; set; } = null!;

    public uint IdAdministrateur { get; set; }

    public bool MobiliteReduite { get; set; }

    public DateTime DateCreation { get; set; }

    public DateTime DateModification { get; set; }

    public virtual Administrateur IdAdministrateurNavigation { get; set; } = null!;

    public virtual ICollection<ImageActivite> Images { get; set; } = new List<ImageActivite>();

    public virtual ICollection<Inscription> Inscriptions { get; set; } = new List<Inscription>();

    public virtual ICollection<PivotInteret> PivotInterets { get; set; } = new List<PivotInteret>();

    public virtual ICollection<PivotPublic> PivotPublics { get; set; } = new List<PivotPublic>();
}
