using System.ComponentModel.DataAnnotations;

namespace Projet.Models
{
    public class Adresse
    {
        [Key]
        public int Id { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Le numéro du bâtiment doit être positif")]
        [Required(ErrorMessage = "Le numéro du bâtiment est obligatoire")]
        public int Numero { get; set; }

        [Required(ErrorMessage = "La rue est obligatoire")]
        [MaxLength(150, ErrorMessage = "La rue ne doit pas faire plus de 150 charactères")]
        public string Rue { get; set; } = string.Empty;

        [Range(0, int.MaxValue, ErrorMessage = "Le numéro d'appartement doit être positif")]
        public int? Appartement { get; set; }

        [MaxLength(500, ErrorMessage = "La description ne doit pas faire plus de 500 caractères")]
        public string? Description { get; set; }

        [Required(ErrorMessage = "La ville est obligatoire")]
        [MaxLength(100, ErrorMessage = "La ville ne doit pas faire plus de 100 charactères")]
        public string Ville { get; set; } = string.Empty;

        [Required(ErrorMessage = "Le code postal est obligatoire")]
        [MaxLength(15, ErrorMessage = "Le code postal ne doit pas faire plus de 15 charactères")]
        [Display(Name = "Code postal")]
        public string CodePostal { get; set; } = string.Empty;

        //Foreign Keys
        public int ProvinceId { get; set; }
        public Province Province { get; set; } = default!;

        public int PaysId { get; set; }
        public Pays Pays { get; set; } = default!;

        //Relations optionnelles
        public int? ClientId { get; set; }
        public virtual Client? Client { get; set; } = default!;

        public virtual Employe? Employe { get; set; } = default!;
    }
}
