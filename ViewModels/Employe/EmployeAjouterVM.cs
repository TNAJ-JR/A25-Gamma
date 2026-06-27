using Projet.Models;
using System.ComponentModel.DataAnnotations;


namespace Projet.ViewModels.Employe
{
    public class EmployeAjouterVM
    {

        //[Required(ErrorMessage = "Veuillez entrer le nom d'utilisateur.")]
        //[StringLength(256)]
        //[Display(Name = "Nom d'utilisateur")]
        //public string UserName { get; set; } = string.Empty;


        [Required(ErrorMessage = "Veuillez entrer le courriel professionnel.")]
        [EmailAddress(ErrorMessage = "Le courriel professionnel n'est pas valide.")]
        [StringLength(256)]
        [Display(Name = "Courriel professionnel")]
        public string Email { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "Le courriel personnel n'est pas valide.")]
        [StringLength(256)]
        [Display(Name = "Courriel personnel (optionnel)")]
        public string? CourrielPersonnel { get; set; }

        [Required(ErrorMessage = "Veuillez entrer le nom.")]
        [StringLength(100)]
        [Display(Name = "Nom")]
        public string? Nom { get; set; }

        [Required(ErrorMessage = "Veuillez entrer le prénom.")]
        [StringLength(100)]
        [Display(Name = "Prénom")]
        public string? Prenom { get; set; }

        [Required(ErrorMessage = "Veuillez entrer le mot de passe.")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "Le mot de passe doit contenir au moins 6 caractères.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mot de passe")]
        public string MotDePasse { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Compare(nameof(MotDePasse), ErrorMessage = "Le mot de passe et sa confirmation ne correspondent pas.")]
        [Display(Name = "Confirmer le mot de passe")]
        public string? ConfirmerMotDePasse { get; set; }

        [Required(ErrorMessage = "Veuillez entrer la date d'embauche.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date d'embauche")]
        public DateOnly? DateEmbauche { get; set; }

        [Required(ErrorMessage = "Veuillez entrer le numéro civique.")]
        [Range(0, int.MaxValue, ErrorMessage = "Le numéro civique doit être positif.")]
        [Display(Name = "Numéro")]
        public int Numero { get; set; }

        [Required(ErrorMessage = "Veuillez entrer la rue.")]
        [MaxLength(150)]
        [Display(Name = "Rue")]
        public string Rue { get; set; } = string.Empty;

        [Range(0, int.MaxValue, ErrorMessage = "Le numéro d'appartement doit être positif.")]
        [Display(Name = "Appartement")]
        public int? Appartement { get; set; }

        [Required(ErrorMessage = "Veuillez entrer la ville.")]
        [MaxLength(100)]
        [Display(Name = "Ville")]
        public string Ville { get; set; } = string.Empty;

        [Required(ErrorMessage = "Veuillez entrer le code postal.")]
        [MaxLength(15)]
        [Display(Name = "Code postal")]
        public string CodePostal { get; set; } = string.Empty;

        [Required(ErrorMessage = "Veuillez entrer la province.")]
        [Display(Name = "Province")]
        public string ProvinceNom { get; set; } = string.Empty;

        [Required(ErrorMessage = "Veuillez entrer le pays.")]
        [Display(Name = "Pays")]
        public string PaysNom { get; set; } = string.Empty;

        [Display(Name = "Rôle")]
        public string Role { get; set; } = Roles.Employe;
    }
}



