using System;
using System.Collections.Generic;

namespace Portail3R.Data.Entities;

public partial class Administrateur
{
    public uint IdAdministrateur { get; set; }

    public string Prenom { get; set; } = null!;

    public string Nom { get; set; } = null!;

    public string Courriel { get; set; } = null!;

    public string MotDePasseHash { get; set; } = null!;

    public string Role { get; set; } = null!;

    public bool? EstActif { get; set; }

    public DateTime DateCreation { get; set; }

    public virtual ICollection<Activite> Activites { get; set; } = new List<Activite>();

    public virtual ICollection<JournalAudit> JournalAudits { get; set; } = new List<JournalAudit>();
}
