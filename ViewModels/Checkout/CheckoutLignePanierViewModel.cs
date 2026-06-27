namespace Projet.ViewModels.Checkout
{
    public class CheckoutLignePanierViewModel
    {
        public string NomCarte { get; set; } = string.Empty;
        public string NumeroCarte { get; set; } = string.Empty;
        public string Condition { get; set; } = string.Empty;
        public bool EstFoil { get; set; }
        public int Quantite { get; set; }
        public decimal PrixUnitaire { get; set; }
        public decimal PrixLigne { get; set; }
    }
}
