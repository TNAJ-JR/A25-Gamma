using System.ComponentModel.DataAnnotations;

namespace Projet.ViewModels.Adresse
{
    public class EditAdresseViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Numéro civique*")]
        [Required(ErrorMessage = "Veuillez entrer le numéro civique.")]
        [Range(0, int.MaxValue, ErrorMessage = "Le numéro civique doit être un entier positif.")]
        public int Numero { get; set; }

        [Display(Name = "Rue*")]
        [Required(ErrorMessage = "Veuillez entrer la rue.")]
        [MaxLength(150, ErrorMessage = "La rue ne doit pas faire plus de 150 caractères.")]
        public string Rue { get; set; } = string.Empty;

        [Display(Name = "Appartement ou suite (optionnel)")]
        public int? Appartement { get; set; }

        [MaxLength(500, ErrorMessage = "La description ne doit pas faire plus de 500 caractères.")]
        public string? Description { get; set; }

        [Display(Name = "Ville*")]
        [Required(ErrorMessage = "Veuillez entrer la ville.")]
        [MaxLength(100, ErrorMessage = "La ville ne doit pas faire plus de 100 caractères.")]
        public string Ville { get; set; } = string.Empty;

        [Required(ErrorMessage = "Veuillez entrer le code postal.")]
        [MaxLength(15, ErrorMessage = "Le code postal ne doit pas faire plus de 15 caractères")]
        [Display(Name = "Code postal*")]
        [RegularExpression(@"^[ABCEGHJ-NPRSTVXYabceghj-nprstv-z]\d[ABCEGHJ-NPRSTV-Zabceghj-nprstv-z][ ]?\d[ABCEGHJ-NPRSTV-Zabceghj-nprstv-z]\d$",
            ErrorMessage = "Le code postal doit être au format canadien (ex. A1A 1A1).")]//Le regex doit accepter les minuscules côté client
        public string CodePostal { get; set; } = string.Empty;

        [Display(Name = "Province*")]
        [Required(ErrorMessage = "Veuillez entrer la province.")]
        public string ProvinceNom { get; set; } = default!;

        [Display(Name = "Pays*")]
        [Required(ErrorMessage = "Veuillez entrer le pays.")]
        public string PaysNom { get; set; } = default!;
    }
}
