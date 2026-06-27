using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models.Carte;

namespace Projet.Services.Inventaire
{
    /// <summary>
    /// Helper partagé pour les opérations de requête communes
    /// </summary>
    public interface IInventaireQueryHelper
    {
        Task<int> GetInventairePrincipalIdAsync();
        Task<int> GetConditionNearMintIdAsync();
        IQueryable<CarteJeu> BuildBaseQuery(string? nomCarte, string? serie);
    }

    public class InventaireQueryHelper : IInventaireQueryHelper
    {
        private readonly ApplicationDBContext _context;

        public InventaireQueryHelper(ApplicationDBContext context)
        {
            _context = context;
        }

        public async Task<int> GetInventairePrincipalIdAsync()
        {
            return await _context.Inventaires
                .AsNoTracking()
                .OrderBy(i => i.Id)
                .Select(i => i.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<int> GetConditionNearMintIdAsync()
        {
            return await _context.Conditions
                .AsNoTracking()
                .Where(c => c.Nom == "Near Mint")
                .Select(c => c.Id)
                .FirstOrDefaultAsync();
        }

        public IQueryable<CarteJeu> BuildBaseQuery(string? nomCarte, string? serie)
        {
            var query = _context.CarteJeux
                .AsNoTracking()
                .Include(cj => cj.Serie)
                .Include(cj => cj.Rarete)
                .Include(cj => cj.ForeignDatas)
                    .ThenInclude(fd => fd.Langue)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(nomCarte))
            {
                var searchTerm = nomCarte.Trim();
                query = query.Where(cj => cj.Nom.Contains(searchTerm) ||
                    cj.ForeignDatas.Any(fd => fd.NomCarte.Contains(searchTerm)));
            }

            if (!string.IsNullOrWhiteSpace(serie))
            {
                query = query.Where(cj => cj.Serie != null && cj.Serie.Nom == serie);
            }

            return query;
        }
    }

    public static class InventaireQueryHelperExtensions
    {
        public static IOrderedQueryable<CarteJeu> ApplySort(IQueryable<CarteJeu> query, string? sortBy, bool sortDesc)
        {
            return sortBy?.ToLower() switch
            {
                "nom" => sortDesc
                    ? query.OrderByDescending(cj => cj.Nom).ThenByDescending(cj => cj.Serie != null ? cj.Serie.Nom : "")
                    : query.OrderBy(cj => cj.Nom).ThenBy(cj => cj.Serie != null ? cj.Serie.Nom : ""),
                "serie" => sortDesc
                    ? query.OrderByDescending(cj => cj.Serie != null ? cj.Serie.Nom : "").ThenByDescending(cj => cj.Nom)
                    : query.OrderBy(cj => cj.Serie != null ? cj.Serie.Nom : "").ThenBy(cj => cj.Nom),
                "rarete" => sortDesc
                    ? query.OrderByDescending(cj => cj.Rarete != null ? cj.Rarete.Nom : "").ThenByDescending(cj => cj.Nom)
                    : query.OrderBy(cj => cj.Rarete != null ? cj.Rarete.Nom : "").ThenBy(cj => cj.Nom),
                _ => query.OrderBy(cj => cj.Nom).ThenBy(cj => cj.Serie != null ? cj.Serie.Nom : "")
            };
        }
    }
}

