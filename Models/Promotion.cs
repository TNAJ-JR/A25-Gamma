using Microsoft.EntityFrameworkCore;
using Projet.Models.CustomValidationAttributes;
using System.ComponentModel.DataAnnotations;

namespace Projet.Models
{
    [Index(nameof(DateDebut))]
    public class Promotion
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "La promotion doit débuter à une certaine date")]
        public DateOnly DateDebut { get; set; }
        [Required(ErrorMessage = "La promotion doit se terminer à une certaine date")]
        [DateApres(nameof(DateDebut), ErrorMessage = "La date de fin doit être après la date de début")]
        public DateOnly DateFin { get; set; }
        [Required(ErrorMessage = "Le texte de la promotion est requis.")]
        public string Texte { get; set; } = string.Empty;
        [Range(0.01, 0.99, ErrorMessage = "Le rabais doit être entre 1 et 99 pourcents.")]
        [Required(ErrorMessage = "Le rabais est requis.")]
        public double Rabais { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "Les clients doivent pouvoir prendre au moins une Carte")]
        public int MaxParClient { get; set; }
        public ICollection<ForeignDataPromotion> PromotionForeignDatas { get; set; } = new List<ForeignDataPromotion>();
        //public ICollection<ForeignData> foreignDatas { get; set; } = new List<ForeignData>();
    }
}
