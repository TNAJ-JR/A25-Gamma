namespace Projet.ViewModels.Resultat
{
    public class ResultItemViewModel
    {
        //Représente une carte individuelle dans les résultats de recherche
        public int ForeignDataId { get; set; }
        public int LangueId { get; set; }
        public string NomCarte { get; set; } = string.Empty;    
        public string UrlImage { get; set; } = string.Empty;
        public bool EstFoil { get; set; }
        public double PrixBase { get; set; }
        //Après rabais
        public double Prix { get; set; }
        public int PourcentageRabais { get; set; }
        public int CoutManaNormalise { get; set; }
        
        // Informations pour l'ajout au panier
        public int? InventaireCarteId { get; set; }
        public int Quantite { get; set; }
        public int MaxParClient { get; set; }  // Limite par défaut
    }
}
