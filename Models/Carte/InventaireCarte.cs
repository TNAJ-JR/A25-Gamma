using Microsoft.EntityFrameworkCore;

namespace Projet.Models.Carte
{
    [Index(nameof(ConditionId))]
    [Index(nameof(ForeignDataId))]
    [Index(nameof(InventaireId))]
    [Index(nameof(EstFoil))]
    [Index(nameof(ForeignDataId), nameof(ConditionId))]
    [Index(nameof(ForeignDataId), nameof(EstFoil))]
    [Index(nameof(InventaireId), nameof(ConditionId))]
    [Index(nameof(InventaireId), nameof(EstFoil))]
    [Index(nameof(InventaireId), nameof(ForeignDataId))]
    public class InventaireCarte
    {
        public int Id { get; set; }
        public int Quantite { get; set; }
        public bool EstFoil { get; set; }

        //Foreign key vers Condition
        public int ConditionId { get; set; }
        public virtual Condition? Condition { get; set; }

        //Foreign key vers ForeignData
        public int ForeignDataId { get; set; }
        public virtual ForeignData? ForeignData { get; set; }

        //Foreign key vers Inventaire
        public int InventaireId { get; set; }
        public Inventaire? Inventaire { get; set; }
    }
}
