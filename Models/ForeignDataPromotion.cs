using Projet.Models.Carte;

namespace Projet.Models
{
    public class ForeignDataPromotion
    {
        public int PromotionId { get; set; }
        public virtual Promotion? Promotion { get; set; }
        public int ForeignDataId { get; set; }
        public virtual ForeignData? ForeignData { get; set; }
        public bool InclutFoil { get; set; } = false;
        public bool InclutNonFoil { get; set; } = false;


    }
}
