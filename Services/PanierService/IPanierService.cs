using Projet.Models;

namespace Projet.Services.PanierService
{
    public interface IPanierService
    {
        Task<Panier> GetAsync();
        Task<int> GetNbLignesAsync();

        Task<Panier> AddOrUpdateByInventaireIdAsync(int inventaireCarteId, int quantite);
        Task<Panier> SetQuantiteAsync(string ligneId, int quantite);
        Task<Panier> RemoveAsync(string ligneId);
        Task<Panier> ViderAsync();
        Task<List<int>> GetInventaireIdsFromPanierAsync(Panier panier);
        Task MergeAnonymousIntoUserAsync();
    }
}
