namespace Projet.ViewModels
{
    public class CarteDetailsViewModel
    {
        public int CarteJeuId { get; set; }
        public int ForeignDataId { get; set; }

        public int InventaireCarteId { get; set; }


        public string Nom { get; set; } = string.Empty;
        public string ImageUrl { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;

        //Prix après rabais
        public double Prix { get; set; }

        public double PrixBase { get; set; }

        public int PourcentageRabais { get; set; }

        public int Quantite { get; set; }
        public int MaxParClient { get; set; }
        public bool EstFoil { get; set; }

        public bool Afoil { get; set; }
        public bool ANonFoil { get; set; }

        public string Pt { get; set; } = string.Empty;
        public int? Loyaute { get; set; }
        public string Cout { get; set; } = string.Empty;

        public string Serie { get; set; } = string.Empty;
        public string Artiste { get; set; } = string.Empty;
        public string Rarete { get; set; } = string.Empty;

        public int? LangueId { get; set; }
        public List<LangueDisponible> LanguesDisponibles { get; set; } = new();
        public string NumeroCarte { get; set; } = string.Empty;
        public List<NumeroDisponible> NumerosDisponibles { get; set; } = new();

        public string Condition { get; set; } = string.Empty;

        public List<CarteDetailsViewModel> CartesSimilaires { get; set; } = new();
    }

    public class LangueDisponible
    {
        public int ForeignDataId { get; set; }
        public bool EstFoil { get; set; }
        public string Nom { get; set; } = string.Empty;
    }
    public class NumeroDisponible
    {
        public int ForeignDataId { get; set; }
        public string NumeroCarte { get; set; } = string.Empty;
    }
}
