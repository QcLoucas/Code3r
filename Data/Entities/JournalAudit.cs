using System;
using System.Collections.Generic;

namespace Portail3R.Data.Entities;

public partial class JournalAudit
{
    public ulong IdJournal { get; set; }

    public uint? IdAdministrateur { get; set; }

    public string Action { get; set; } = null!;

    public string TypeEntite { get; set; } = null!;

    public uint? IdEntite { get; set; }

    public string? Details { get; set; }

    public DateTime DateAction { get; set; }

    public virtual Administrateur? IdAdministrateurNavigation { get; set; }
}
