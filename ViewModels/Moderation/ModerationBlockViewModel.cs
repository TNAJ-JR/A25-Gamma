using System.ComponentModel.DataAnnotations;

namespace Projet.ViewModels.Moderation
{
    public class ModerationBlockViewModel
    {
        [Required, EmailAddress]
        [Display(Name = "Courriel de l'utilisateur à bloquer/débloquer")]
        public string Email { get; set; } = string.Empty;
    }
}
