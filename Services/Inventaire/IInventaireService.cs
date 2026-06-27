using Projet.Models.Carte;

namespace Projet.Services.Inventaire
{
    public class InventaireCarteJeuDto
    {
        public CarteJeu CarteJeu { get; set; } = null!;
        public InventaireCarte? InventaireCarte { get; set; } // Null si pas encore créé
        public List<ForeignData> ForeignDatasDisponibles { get; set; } = new List<ForeignData>();
        public ForeignData? ForeignDataParDefaut { get; set; } // ForeignData anglaise par défaut
        public bool EstFoil { get; set; } // Indique si cette ligne est pour foil (true) ou non-foil (false)
        public int MaxClient { get; set; }
    }

    public class InventaireItemUpdateDto
    {
        public int CarteJeuId { get; set; }
        public int? InventaireCarteId { get; set; } // Null si nouvelle création
        public int? ForeignDataId { get; set; } // Null si pas sélectionné
        public int Quantite { get; set; }
        public int QuantiteInitiale { get; set; }
        public int ConditionId { get; set; }
        public bool EstFoil { get; set; }
        public int MaxClient { get; set; }
    }

    public interface IInventaireService
    {
        Task<List<InventaireCarteJeuDto>> GetInventaireAsync(string? nomCarte = null, string? serie = null, string? filtreInventaire = null, int page = 1, int pageSize = 20, string? sortBy = null, bool sortDesc = false);
        Task<int> GetTotalCountAsync(string? nomCarte = null, string? serie = null, string? filtreInventaire = null, string? sortBy = null, bool sortDesc = false);
        Task<(bool Success, string Message, int ModificationsBloquees, int Creations, int ModificationsAppliquees)> SaveInventaireAsync(List<InventaireItemUpdateDto> updates, bool isGerant = false);
        Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForForeignDataAsync(int inventaireCarteId, int nouveauForeignDataId, bool estFoil);
        Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForConditionAsync(int inventaireCarteId, int foreignDataId, int conditionId, bool estFoil);
        Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForFinitionAsync(int inventaireCarteId, int foreignDataId, int conditionId, bool estFoil);
        Task ReduceInventoryAsync(int inventaireCarteId, int qte);
        Task AddToInventoryAsync(int inventaireCarteId, int qte);
    }
}

