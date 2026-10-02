namespace Portail3R.Data.Entities;

public partial class Public
{
    public uint IdPublic { get; set; }

    public string NomPublic { get; set; } = null!;

    public virtual ICollection<PivotPublic> PivotPublics { get; set; } = new List<PivotPublic>();
}