namespace Portail3R.Data.Entities;

public partial class Log
{
    public int IdLog { get; set; }

    public string TableChange { get; set; } = null!;

    public string AdminResponsable { get; set; } = null!;

    public string NomChangement { get; set; } = null!;

    public DateTime DateChangement { get; set; }

    public string NatureChangement { get; set; } = null!;
}
