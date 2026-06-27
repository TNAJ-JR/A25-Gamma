namespace Projet.Services.Inventaire
{
    /// <summary>
    /// Service façade qui délègue aux services spécialisés.
    /// Maintient la compatibilité avec le code existant.
    /// </summary>
    public class InventaireService : IInventaireService
    {
        private readonly IInventaireQueryService _queryService;
        private readonly IInventaireUpdateService _updateService;

        public InventaireService(
            IInventaireQueryService queryService,
            IInventaireUpdateService updateService)
        {
            _queryService = queryService;
            _updateService = updateService;
        }

        #region Query Operations (délégué à IInventaireQueryService)

        public Task<List<InventaireCarteJeuDto>> GetInventaireAsync(
            string? nomCarte = null,
            string? serie = null,
            string? filtreInventaire = null,
            int page = 1,
            int pageSize = 20,
            string? sortBy = null,
            bool sortDesc = false)
        {
            return _queryService.GetInventaireAsync(nomCarte, serie, filtreInventaire, page, pageSize, sortBy, sortDesc);
        }

        public Task<int> GetTotalCountAsync(
            string? nomCarte = null,
            string? serie = null,
            string? filtreInventaire = null,
            string? sortBy = null,
            bool sortDesc = false)
        {
            return _queryService.GetTotalCountAsync(nomCarte, serie, filtreInventaire, sortBy, sortDesc);
        }

        public Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForForeignDataAsync(
            int inventaireCarteId,
            int nouveauForeignDataId,
            bool estFoil)
        {
            return _queryService.GetQuantiteForForeignDataAsync(inventaireCarteId, nouveauForeignDataId, estFoil);
        }

        public Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForConditionAsync(
            int inventaireCarteId,
            int foreignDataId,
            int conditionId,
            bool estFoil)
        {
            return _queryService.GetQuantiteForConditionAsync(inventaireCarteId, foreignDataId, conditionId, estFoil);
        }

        public Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForFinitionAsync(
            int inventaireCarteId,
            int foreignDataId,
            int conditionId,
            bool estFoil)
        {
            return _queryService.GetQuantiteForFinitionAsync(inventaireCarteId, foreignDataId, conditionId, estFoil);
        }

        #endregion

        #region Update Operations (délégué à IInventaireUpdateService)

        public Task<(bool Success, string Message, int ModificationsBloquees, int Creations, int ModificationsAppliquees)> SaveInventaireAsync(
            List<InventaireItemUpdateDto> updates,
            bool isGerant = false)
        {
            return _updateService.SaveInventaireAsync(updates, isGerant);
        }

        public Task ReduceInventoryAsync(int inventaireCarteId, int qte)
        {
            return _updateService.ReduceInventoryAsync(inventaireCarteId, qte);
        }

        public Task AddToInventoryAsync(int inventaireCarteId, int qte)
        {
            return _updateService.AddToInventoryAsync(inventaireCarteId, qte);
        }

        #endregion
    }
}
