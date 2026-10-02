namespace Portail3R.Data.Entities;

public partial class PivotPublic
{
    public uint IdPublic { get; set; }

    public uint IdActivite { get; set; }

    public virtual Public Public { get; set; } = null!;

    public virtual Activite Activite { get; set; } = null!;
}