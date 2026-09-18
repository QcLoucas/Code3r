using Portail3R.Models;

namespace Portail3R.Services;

/*
    Classe qui contient la logique permettant de gérer les activités et les inscriptions
*/
public class ActivityService
{
    // Compatibilité temporaire avec les composants qui l'injectent encore.
    public void Register(int activityId, ActivityRegister model)
    {
        Console.WriteLine(
            $"Inscription pour : {model.FirstName} {model.LastName} for activity {activityId}"
        );
    }
}
