using Microsoft.EntityFrameworkCore;
using Projet.Data;

namespace Projet.Services.Inventaire
{
    public interface IInventaireLookupService
    {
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

    public class InventaireLookupService : IInventaireLookupService
    {
        private readonly ApplicationDBContext _context;

        public InventaireLookupService(ApplicationDBContext context)
        {
            _context = context;
        }

        public async Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForForeignDataAsync(
            int inventaireCarteId,
            int nouveauForeignDataId,
            bool estFoil)
        {
            var inventaireCarteActuel = await _context.InventaireCartes
                .FirstOrDefaultAsync(ic => ic.Id == inventaireCarteId);

            if (inventaireCarteActuel == null)
                return (null, 0);

            return await FindInventaireCarteAsync(
                nouveauForeignDataId,
                inventaireCarteActuel.ConditionId,
                inventaireCarteActuel.InventaireId,
                estFoil);
        }

        public async Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForConditionAsync(
            int inventaireCarteId,
            int foreignDataId,
            int conditionId,
            bool estFoil)
        {
            var inventaireCarteActuel = await _context.InventaireCartes
                .FirstOrDefaultAsync(ic => ic.Id == inventaireCarteId);

            if (inventaireCarteActuel == null)
                return (null, 0);

            return await FindInventaireCarteAsync(
                foreignDataId,
                conditionId,
                inventaireCarteActuel.InventaireId,
                estFoil);
        }

        public async Task<(int? InventaireCarteId, int Quantite)> GetQuantiteForFinitionAsync(
            int inventaireCarteId,
            int foreignDataId,
            int conditionId,
            bool estFoil)
        {
            var inventaireCarteActuel = await _context.InventaireCartes
                .FirstOrDefaultAsync(ic => ic.Id == inventaireCarteId);

            if (inventaireCarteActuel == null)
                return (null, 0);

            return await FindInventaireCarteAsync(
                foreignDataId,
                conditionId,
                inventaireCarteActuel.InventaireId,
                estFoil);
        }

        private async Task<(int? InventaireCarteId, int Quantite)> FindInventaireCarteAsync(
            int foreignDataId,
            int conditionId,
            int inventaireId,
            bool estFoil)
        {
            var result = await _context.InventaireCartes
                .Where(ic => ic.ForeignDataId == foreignDataId
                    && ic.ConditionId == conditionId
                    && ic.InventaireId == inventaireId
                    && ic.EstFoil == estFoil)
                .GroupBy(ic => new { ic.ForeignDataId, ic.ConditionId, ic.InventaireId, ic.EstFoil })
                .Select(g => new { Id = g.Min(ic => ic.Id), Quantite = g.Sum(ic => ic.Quantite) })
                .OrderBy(x => x.Id)
                .FirstOrDefaultAsync();

            return result != null ? (result.Id, result.Quantite) : (null, 0);
        }
    }
}


