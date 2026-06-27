using Microsoft.EntityFrameworkCore;
using Projet.Data;

namespace Projet.Services.Inventaire
{
    public interface IInventaireCountService
    {
        Task<int> GetTotalCountAsync(
            string? nomCarte = null,
            string? serie = null,
            string? filtreInventaire = null,
            string? sortBy = null,
            bool sortDesc = false);
    }

    public class InventaireCountService : IInventaireCountService
    {
        private readonly ApplicationDBContext _context;
        private readonly IInventaireQueryHelper _helper;

        public InventaireCountService(ApplicationDBContext context, IInventaireQueryHelper helper)
        {
            _context = context;
            _helper = helper;
        }

        public async Task<int> GetTotalCountAsync(
            string? nomCarte = null,
            string? serie = null,
            string? filtreInventaire = null,
            string? sortBy = null,
            bool sortDesc = false)
        {
            var baseQuery = _helper.BuildBaseQuery(nomCarte, serie);
            var inventaireId = await _helper.GetInventairePrincipalIdAsync();

            // Apply the same sorting/filtering used by search so the count matches the page content.
            var orderedQuery = InventaireQueryHelperExtensions.ApplySort(baseQuery, sortBy, sortDesc);

            // We'll use the ordered query to build a subquery of CarteJeu ids to restrict counts.
            var baseIdsQuery = orderedQuery.Select(cj => cj.Id).AsQueryable();

            var filtreLower = string.IsNullOrWhiteSpace(filtreInventaire) ? null : filtreInventaire.ToLowerInvariant();
            var enInventaireSeulement = filtreLower == "eninventaireseulement";

            // If there is an inventory, counting differs when "en inventaire seulement" is requested:
            // - enInventaireSeulement: count distinct (CarteJeuId, EstFoil) pairs from InventaireCartes with Quantite > 0
            // - otherwise: count availability by ForeignData (distinct CarteJeuId for AFoil/ANonFoil)
            if (inventaireId > 0)
            {
                if (enInventaireSeulement)
                {
                    // Count distinct pairs (CarteJeuId, EstFoil) where quantity > 0 and the CarteJeu is in baseIdsQuery
                    var countPairs = await _context.InventaireCartes
                        .AsNoTracking()
                        .Where(ic => ic.InventaireId == inventaireId && ic.Quantite > 0 && ic.ForeignData != null)
                        .Where(ic => baseIdsQuery.Contains(ic.ForeignData!.CarteJeuId))
                        .Select(ic => new { CarteJeuId = ic.ForeignData!.CarteJeuId, ic.EstFoil })
                        .Distinct()
                        .CountAsync();

                    return countPairs;
                }
                else
                {
                    // Not restricted to "en inventaire seulement": count lines available by foreign data availability.
                    var countNonFoil = await _context.ForeignData
                        .AsNoTracking()
                        .Where(fd => fd.ANonFoil)
                        .Where(fd => baseIdsQuery.Contains(fd.CarteJeuId))
                        .Select(fd => fd.CarteJeuId)
                        .Distinct()
                        .CountAsync();

                    var countFoil = await _context.ForeignData
                        .AsNoTracking()
                        .Where(fd => fd.AFoil)
                        .Where(fd => baseIdsQuery.Contains(fd.CarteJeuId))
                        .Select(fd => fd.CarteJeuId)
                        .Distinct()
                        .CountAsync();

                    return countNonFoil + countFoil;
                }
            }

            // If no inventory exists, behaviour equals counting all possible lines (foil + non-foil) for the base query
            var nf = await _context.ForeignData
                .AsNoTracking()
                .Where(fd => fd.ANonFoil)
                .Where(fd => baseIdsQuery.Contains(fd.CarteJeuId))
                .Select(fd => fd.CarteJeuId)
                .Distinct()
                .CountAsync();

            var f = await _context.ForeignData
                .AsNoTracking()
                .Where(fd => fd.AFoil)
                .Where(fd => baseIdsQuery.Contains(fd.CarteJeuId))
                .Select(fd => fd.CarteJeuId)
                .Distinct()
                .CountAsync();

            return nf + f;
        }
    }
}

