// ViewModels/Employe/EmployeEditVM.cs
using System.ComponentModel.DataAnnotations;

namespace Projet.ViewModels.Employe
{
    public class EmployeEditVM
    {
        [Required]
        public string Id { get; set; } = string.Empty;

        [Required, EmailAddress, StringLength(256)]
        public string Email { get; set; } = string.Empty;

       

        [Required, StringLength(256)]
        [Display(Name = "Nom d'utilisateur")]
        public string UserName { get; set; } = string.Empty;

        [Phone]
        [Display(Name = "Téléphone")]
        public string? PhoneNumber { get; set; }

        [Display(Name = "2FA activée")]
        public bool TwoFactorEnabled { get; set; }
    }
}
