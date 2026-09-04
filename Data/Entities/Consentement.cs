using System;
using System.Collections.Generic;

namespace Portail3R.Data.Entities;

public partial class Consentement
{
    public uint IdConsentement { get; set; }

    public uint IdInscription { get; set; }

    public bool Accepte { get; set; }

    public string VersionAvis { get; set; } = null!;

    public DateTime DateConsentement { get; set; }

    public DateTime? DateRetrait { get; set; }

    public virtual Inscription IdInscriptionNavigation { get; set; } = null!;
}
