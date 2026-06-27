using Projet.Models.Carte;
using Projet.Models.CustomValidationAttributes;
using System.ComponentModel.DataAnnotations;

namespace Projet.ViewModels.Promotion
{
    public class PromotionCreateViewModel
    {
        [Required(ErrorMessage = "Le texte de la promotion est requis.")]
        public string Texte { get; set; } = string.Empty;
        [Required(ErrorMessage = "La promotion doit commencer à une certaine date")]
        public DateOnly DateDebut { get; set; } = DateOnly.FromDateTime(DateTime.Now);//S'il n'y a pas de date de début, on met la date actuelle
        [Required(ErrorMessage = "La promotion doit se terminer à une certaine date")]
        [DateApres(nameof(DateDebut), ErrorMessage = "La date de fin doit être après la date de début")]
        public DateOnly DateFin { get; set; } = DateOnly.FromDateTime(DateTime.Now.AddDays(7));//S'il n'y a pas de date de fin, on met 7 jours après la date actuelle
        [Range(1, 99, ErrorMessage = "Le rabais doit être 1% et 99%")]
        [Required(ErrorMessage = "Le rabais est requis")]
        public double Rabais { get; set; }//L'utilisateur recontre le rabais en pourcentage (ex: 25,5 pour 25,5%)
        [Range(1, int.MaxValue, ErrorMessage = "Les clients doivent pouvoir prendre au moins une Carte")]
        [Required(ErrorMessage = "Le maximum par client est requis")]
        public int MaxParClient { get; set; }
        public List<List<(ForeignData foreignData, bool FoilSelection, bool NonFoilSelection)>> CartesPromo { get; set; } = new();
        //Pour la pagination
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public int Total { get; set; }
    }
}
