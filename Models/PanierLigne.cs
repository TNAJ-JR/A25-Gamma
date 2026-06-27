using System.ComponentModel.DataAnnotations.Schema;

namespace Projet.Models
{
    public class PanierLigne
    {
        public int Id { get; set; }

        public string LigneId { get; set; } = string.Empty;

        public int PanierId { get; set; }
        public Panier? Panier { get; set; }

        public int ForeignDataId { get; set; }
        public int InventaireCarteId { get; set; }
        public string NumeroCarte { get; set; } = string.Empty;
        public bool EstFoil { get; set; }
        public int ConditionId { get; set; }

        public string NomCarte { get; set; } = string.Empty;
        public string UrlImage { get; set; } = string.Empty;

        public double PrixUnitaire { get; set; }
        public int Quantite { get; set; }

        [NotMapped]
        public double SousTotal => Math.Round(PrixUnitaire * Math.Max(0, Quantite), 2);
    }
}
