namespace Portail3R.Models;

public class ActivityRegister
{
    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Le prénom est obligatoire.")]
    public string FirstName { get; set; } = "";

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Le nom est obligatoire.")]
    public string LastName { get; set; } = "";

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "Le courriel est obligatoire.")]
    [System.ComponentModel.DataAnnotations.EmailAddress(ErrorMessage = "Le courriel n'est pas valide.")]
    public string Email { get; set; } = "";
}
