using System.ComponentModel.DataAnnotations;

namespace Projet.ViewModels.Commande
{
    public class LigneRemboursementViewModel
    {
        public int CommandeLigneId { get; set; }
        public string NomCarte { get; set; } = string.Empty;
        public string NumeroCarte { get; set; } = string.Empty;
        public bool EstFoil { get; set; }
        public string Condition { get; set; } = string.Empty;
        public string Langue { get; set; } = string.Empty;
        public string UrlImage { get; set; } = string.Empty;

        [Required(ErrorMessage = "Veuillez entrer une quantité")]
        [Range(0, int.MaxValue, ErrorMessage = "La quantité à rembourser doit être un nombre positif.")]
        public int QuantiteARembourser { get; set; }
        public int QuantiteComandee { get; set; }
        public int QuantiteDejaRemboursee { get; set; }
        public int QuantiteRestante => QuantiteComandee - QuantiteDejaRemboursee;

        public int PrixUnitaireAvecTaxes { get; set; }
    }
}
