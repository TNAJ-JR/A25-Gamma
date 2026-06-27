namespace Projet.ViewModels.PanierVM
{
    public class PanierLigneVM
    {
        public string LigneId { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public string Nom { get; set; } = string.Empty;

        public double PrixUnitaire { get; set; }
        public bool EnSolde { get; set; }
        public int Quantite { get; set; }
        public double SousTotal { get; set; }

        public string Condition { get; set; } = "Near Mint";

        public int MaxQuantite { get; set; } = 1;

        public bool PrixChange { get; set; }
        public bool QuantiteChange { get; set; }



    }
}
