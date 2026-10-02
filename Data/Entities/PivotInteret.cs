namespace Portail3R.Data.Entities;

public partial class PivotInteret
{
    public uint IdInteret { get; set; }

    public uint IdActivite { get; set; }

    public virtual Interet Interet { get; set; } = null!;

    public virtual Activite Activite { get; set; } = null!;
}