namespace Projet.ViewModels.Inventaire
{
    public class InventaireIndexViewModel
    {
        public List<InventaireItemViewModel> Items { get; set; } = new List<InventaireItemViewModel>();
        public string? NomCarte { get; set; }
        public string? Serie { get; set; }
        public List<string> SeriesDisponibles { get; set; } = new List<string>();
        public List<ConditionOption> ConditionsDisponibles { get; set; } = new List<ConditionOption>();
        public int PageCourante { get; set; } = 1;
        public int TotalPages { get; set; }
        public int TotalItems { get; set; }
        public int PageSize { get; set; } = 20;
        public bool IsGerant { get; set; } = false;
        public string? SortBy { get; set; }
        public bool SortDesc { get; set; } = false;
        public string FiltreInventaire { get; set; } = "toutes";
    }

    public class ConditionOption
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
    }
}

