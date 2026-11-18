namespace Portail3R.Services;

public sealed class PlacesNotifier
{
    public event Action<uint>? PlacesModifiees;

    public void Notifier(uint idActivite)
    {
        foreach (var abonne in PlacesModifiees?.GetInvocationList() ?? [])
        {
            try
            {
                ((Action<uint>)abonne)(idActivite);
            }
            catch
            {
                
            }
        }
    }
}
