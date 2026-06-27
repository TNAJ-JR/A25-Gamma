using Projet.Models;

namespace Projet.Services.Commande
{
    public interface ICommandeService
    {
        Task<List<Models.Commande>> GetUserCommandesAsync(string userId);

        Task<Models.Commande?> GetCommandeByIdAsync(int id);

        Task UpdateAsync(Models.Commande commande);

        Task<Models.Commande> CreerCommandeMagasinAsync(
            string email,
            List<CommandeLigne> lignes,
            int montantTotalTTC);
    }
}
