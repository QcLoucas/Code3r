using System;
using System.Collections.Generic;

namespace Portail3R.Data.Entities;

public partial class Citoyen
{
    public uint IdCitoyen { get; set; }

    public string Prenom { get; set; } = null!;

    public string Nom { get; set; } = null!;

    public string Courriel { get; set; } = null!;

    public DateTime DateCreation { get; set; }

    public DateTime? DateAnonymisation { get; set; }

    public virtual ICollection<Inscription> Inscriptions { get; set; } = new List<Inscription>();
}
