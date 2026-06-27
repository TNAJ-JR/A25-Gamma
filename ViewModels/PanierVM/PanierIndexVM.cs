namespace Projet.ViewModels.PanierVM
{
    public class PanierIndexVM
    {
        public List<PanierLigneVM> Lignes { get; set; } = new();
        public double SousTotal { get; set; }
        public int TotalArticles { get; set; }
        public bool Changement { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalItems { get; set; }
        public int TotalPages { get; set; }
    }
}
