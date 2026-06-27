using System.ComponentModel.DataAnnotations;

namespace Projet.ViewModels.Employe
{
    public class EmployeEditDetailsVM
    {

        [Required]
        public int EmployeId { get; set; }


        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Veuillez entrer une adresse courriel.")]
        [EmailAddress(ErrorMessage = "Format de courriel invalide.")]
        [Display(Name = "Adresse courriel")]
        [StringLength(256)]
        public string Email { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Format de courriel invalide.")]
        [Display(Name = "Adresse courriel Personnel")]
        [StringLength(256)]
        public string CourrielPersonnel { get; set; } = string.Empty;


        [Display(Name = "Nom")]
        [StringLength(100)]
        [Required(ErrorMessage = "Veuillez entrer un nom.")]
        public string? Nom { get; set; }

        [Display(Name = "Prénom")]
        [StringLength(100)]
        [Required(ErrorMessage = "Veuillez entrer un prénom.")]
        public string? Prenom { get; set; }


        [Display(Name = "Date d'embauche")]
        [Required(ErrorMessage = "Veuillez sélectionner une date d'embauche.")]
        public DateOnly? DateEmbauche { get; set; }

        [Display(Name = "Date de fin d'emploi")]
        public DateOnly? DateFinEmploi { get; set; }
    }
}
