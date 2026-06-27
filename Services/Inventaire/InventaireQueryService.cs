namespace Projet.Services.Inventaire
{
    public interface IInventaireQueryService
    {
        Task<List<InventaireCarteJeuDto>> GetInventaireAsync(
            string? nomCarte = null,
            string? serie = null,
            string? filtreInventaire = null,
            int page = 1,
            int pageSize = 20,
            string? sortBy = null,
            bool sortDesc = false);

        Task<int> GetTotalCountAsync(
            string? nomCarte = null,
            string? serie = null,
            string? filtreInventaire = null,
            string? sortBy = null,
            bool sortDesc = false);

        Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForForeignDataAsync(
            int inventaireCarteId,
            int nouveauForeignDataId,
            bool estFoil);

        Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForConditionAsync(
            int inventaireCarteId,
            int foreignDataId,
            int conditionId,
            bool estFoil);

        Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForFinitionAsync(
            int inventaireCarteId,
            int foreignDataId,
            int conditionId,
            bool estFoil);
    }

    /// <summary>
    /// Service façade qui délègue aux services spécialisés pour les requêtes.
    /// Maintient la compatibilité avec le code existant.
    /// </summary>
    public class InventaireQueryService : IInventaireQueryService
    {
        private readonly IInventaireSearchService _searchService;
        private readonly IInventaireCountService _countService;
        private readonly IInventaireLookupService _lookupService;

        public InventaireQueryService(
            IInventaireSearchService searchService,
            IInventaireCountService countService,
            IInventaireLookupService lookupService)
        {
            _searchService = searchService;
            _countService = countService;
            _lookupService = lookupService;
        }

        public Task<List<InventaireCarteJeuDto>> GetInventaireAsync(
            string? nomCarte = null,
            string? serie = null,
            string? filtreInventaire = null,
            int page = 1,
            int pageSize = 20,
            string? sortBy = null,
            bool sortDesc = false)
        {
            return _searchService.GetInventaireAsync(nomCarte, serie, filtreInventaire, page, pageSize, sortBy, sortDesc);
        }

        public Task<int> GetTotalCountAsync(
            string? nomCarte = null,
            string? serie = null,
            string? filtreInventaire = null,
            string? sortBy = null,
            bool sortDesc = false)
        {
            return _countService.GetTotalCountAsync(nomCarte, serie, filtreInventaire, sortBy, sortDesc);
        }

        public Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForForeignDataAsync(
            int inventaireCarteId,
            int nouveauForeignDataId,
            bool estFoil)
        {
            return _lookupService.GetQuantiteForForeignDataAsync(inventaireCarteId, nouveauForeignDataId, estFoil);
        }

        public Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForConditionAsync(
            int inventaireCarteId,
            int foreignDataId,
            int conditionId,
            bool estFoil)
        {
            return _lookupService.GetQuantiteForConditionAsync(inventaireCarteId, foreignDataId, conditionId, estFoil);
        }

        public Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForFinitionAsync(
            int inventaireCarteId,
            int foreignDataId,
            int conditionId,
            bool estFoil)
        {
            return _lookupService.GetQuantiteForFinitionAsync(inventaireCarteId, foreignDataId, conditionId, estFoil);
        }
    }
}
