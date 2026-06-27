using System.ComponentModel.DataAnnotations.Schema;

namespace Projet.Models
{
    public class CommandeLigne
    {
        public int Id { get; set; }

        public int CommandeId { get; set; }
        public Commande? Commande { get; set; }

        public int ForeignDataId { get; set; }
        public int InventaireCarteId { get; set; }
        public string NomCarte { get; set; } = string.Empty;
        public string NumeroCarte { get; set; } = string.Empty;
        public string ConditionCarte { get; set; } = string.Empty;
        public string Langue { get; set; } = string.Empty;
        public bool EstFoil { get; set; }
        public int Quantite { get; set; }
        public string UrlImage { get; set; } = string.Empty;
        public int PrixUnitaire { get; set; }
        public int PrixUnitaireAvecTaxes { get; set; }

        [NotMapped]
        public int SousTotal => PrixUnitaire * Quantite;
        [NotMapped]
        public int SousTotalAvecTaxes => PrixUnitaireAvecTaxes * Quantite;
    }
}
