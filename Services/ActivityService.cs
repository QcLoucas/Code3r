using Portail3R.Models;

namespace Portail3R.Services;

public class ActivityService
{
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

    public List<Activity> GetActivities()
    {
        return activities;
    }

    public Activity? GetActivity(int id)
    {
        return activities.FirstOrDefault(a => a.Id == id);
    }

    public void Register(int activityId, ActivityRegistrationModel model)
    {
        // sauvegarder le form
        Console.WriteLine(
            $"Registration: {model.FirstName} {model.LastName} for activity {activityId}"
        );
    }
}
