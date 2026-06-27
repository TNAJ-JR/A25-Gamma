using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Projet.Models.Carte
{
    [Index(nameof(NomCarte))]
    [Index(nameof(UUID))]
    [Index(nameof(PrixFoil))]
    [Index(nameof(PrixNonFoil))]
    public class ForeignData
    {
        public int Id { get; set; }
        [MaxLength(36)]
        public string UUID { get; set; } = string.Empty;
        [MaxLength(200)]
        public string NomCarte { get; set; } = string.Empty;
        public string? TexteCarte { get; set; } = string.Empty;
        public string NumeroCarte { get; set; } = string.Empty; //NumeroCarte peut avoir des lettres, par exemple Traveling Chocobo à 551 et 551a
        public bool AFoil { get; set; }
        public bool ANonFoil { get; set; }
        public int MaxClientNonFoil { get; set; }
        public int LangueId { get; set; }
        public virtual Langue? Langue { get; set; }
        public string UrlImage { get; set; } = string.Empty;
        public string? TypeComplet { get; set; } = string.Empty;
        public int CarteJeuId { get; set; }
        public virtual CarteJeu? CarteJeu { get; set; }
        public bool EstCoteFace { get; set; }
        public int? AutreFaceId { get; set; }
        public virtual ForeignData? AutreFace { get; set; }
        public double? PrixFoil { get; set; }
        public double? PrixNonFoil { get; set; }
        public int MaxClientFoil { get; set; }
        public ICollection<ForeignDataPromotion> PromotionForeignDatas { get; set; } = new List<ForeignDataPromotion>();
    }
}