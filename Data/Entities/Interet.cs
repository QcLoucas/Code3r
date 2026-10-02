namespace Portail3R.Data.Entities;

public partial class Interet
{
    public uint IdInteret { get; set; }

    public string NomInteret { get; set; } = null!;

    public virtual ICollection<PivotInteret> PivotInterets { get; set; } = new List<PivotInteret>();
}