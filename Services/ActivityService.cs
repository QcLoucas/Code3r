using Portail3R.Models;

namespace Portail3R.Services;

/*
    Classe qui contient la logique permettant de gérer les activités et les inscriptions
*/
public class ActivityService
{
    // =========      TEMPORAIRE -> FAUSSE BASE DE DONNÉE ==========
    private readonly List<Activity> activities =
    [
        new Activity
        {
            Id = 1,
            Name = "Swimming",
            Description = "Learn the basics of swimming."
        },
        new Activity
        {
            Id = 2,
            Name = "Hiking",
            Description = "A beginner-friendly hiking activity."
        },
        new Activity
        {
            Id = 3,
            Name = "Cooking",
            Description = "Learn how to prepare simple meals."
        }
    ];
    // =============================================================

    // On liste les activités
    public List<Activity> GetActivities()
    {
        return activities;
    }

    // On trouve l'activité en question
    public Activity? GetActivity(int id)
    {
        return activities.FirstOrDefault(a => a.Id == id);
    }

    // On sauvegarde le formulaire remplie par l'utilisateur
    public void Register(int activityId, ActivityRegister model)
    {
        Console.WriteLine(
            $"Inscription pour : {model.FirstName} {model.LastName} for activity {activityId}"
        );
    }
}
