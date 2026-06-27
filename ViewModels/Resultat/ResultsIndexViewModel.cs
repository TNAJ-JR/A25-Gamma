namespace Projet.ViewModels.Resultat
{
    public class ResultsIndexViewModel
    {
        // Représente le VM pour la page d'index des résultats de recherche
        public string? Query { get; set; }
        public string Sort { get; set; } = "nom";
        public string Order { get; set; } = "asc";
        public string Affichage { get; set; } = "toutes";
        public int TotalCount { get; set; }

        //Liste des cartes à afficher
        public List<ResultItemViewModel> Cartes { get; set; } = new();

        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 9;
        public int TotalPages { get; set; } = 1;
        public bool IsAdvancedSearch { get; set; }
    }
}
