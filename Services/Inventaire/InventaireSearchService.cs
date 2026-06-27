using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models.Carte;

namespace Projet.Services.Inventaire
{
    public interface IInventaireSearchService
    {
        Task<List<InventaireCarteJeuDto>> GetInventaireAsync(
            string? nomCarte = null,
            string? serie = null,
            string? filtreInventaire = null,
            int page = 1,
            int pageSize = 20,
            string? sortBy = null,
            bool sortDesc = false);
    }

    public class InventaireSearchService : IInventaireSearchService
    {
        private readonly ApplicationDBContext _context;
        private readonly IInventaireQueryHelper _helper;

        public InventaireSearchService(ApplicationDBContext context, IInventaireQueryHelper helper)
        {
            _context = context;
            _helper = helper;
        }

        public async Task<List<InventaireCarteJeuDto>> GetInventaireAsync(
            string? nomCarte = null,
            string? serie = null,
            string? filtreInventaire = null,
            int page = 1,
            int pageSize = 20,
            string? sortBy = null,
            bool sortDesc = false)
        {
            var inventaireId = await _helper.GetInventairePrincipalIdAsync();
            if (inventaireId == 0)
                return new List<InventaireCarteJeuDto>();

            var conditionDefaultId = await _helper.GetConditionNearMintIdAsync();
            var baseQuery = _helper.BuildBaseQuery(nomCarte, serie);
            var orderedQuery = InventaireQueryHelperExtensions.ApplySort(baseQuery, sortBy, sortDesc);

            // Charger les cartes par batch jusqu'à avoir assez de lignes pour la page demandée.
            // IMPORTANT: we project only the minimal CarteJeu fields here and load ForeignData + InventaireCartes
            // per-batch to avoid loading entire graphs for the whole query.
            var allResults = new List<InventaireCarteJeuDto>();
            var skipCards = 0;
            const int batchSize = 50; // Charger 50 cartes à la fois
            var targetStartIndex = (page - 1) * pageSize;
            var targetEndIndex = targetStartIndex + pageSize;

            while (allResults.Count < targetEndIndex)
            {
                // Project minimal CarteJeu fields for this batch to reduce database payload
                var batchCards = await orderedQuery
                    .Skip(skipCards)
                    .Take(batchSize)
                    .Select(cj => new
                    {
                        cj.Id,
                        cj.Nom,
                        cj.UrlImage,
                        SerieNom = cj.Serie != null ? cj.Serie.Nom : null,
                        RareteNom = cj.Rarete != null ? cj.Rarete.Nom : null
                    })
                    .AsNoTracking()
                    .ToListAsync();

                if (!batchCards.Any())
                    break; // Plus de cartes disponibles

                // Map projection to lightweight CarteJeu instances (untracked, minimal)
                var carteJeuxLight = batchCards.Select(x => new CarteJeu
                {
                    Id = x.Id,
                    Nom = x.Nom,
                    UrlImage = x.UrlImage,
                    Serie = x.SerieNom != null ? new Serie { Nom = x.SerieNom } : null,
                    Rarete = x.RareteNom != null ? new Rarete { Nom = x.RareteNom } : null,
                    ForeignDatas = new List<ForeignData>() // filled below
                }).ToList();

                var carteJeuIds = carteJeuxLight.Select(c => c.Id).ToList();

                // Load only the ForeignData rows needed for this batch (minimal fields + Langue)
                var foreignDatas = await _context.ForeignData
                    .AsNoTracking()
                    .Where(fd => carteJeuIds.Contains(fd.CarteJeuId))
                    .Include(fd => fd.Langue)
                    .Select(fd => new ForeignData
                    {
                        Id = fd.Id,
                        CarteJeuId = fd.CarteJeuId,
                        NomCarte = fd.NomCarte,
                        NumeroCarte = fd.NumeroCarte,
                        LangueId = fd.LangueId,
                        Langue = fd.Langue != null ? new Langue { Id = fd.Langue.Id, Nom = fd.Langue.Nom } : null,
                        AFoil = fd.AFoil,
                        ANonFoil = fd.ANonFoil,
                        UrlImage = fd.UrlImage,
                        PrixFoil = fd.PrixFoil,
                        PrixNonFoil = fd.PrixNonFoil,
                        MaxClientFoil = fd.MaxClientFoil,
                        MaxClientNonFoil = fd.MaxClientNonFoil,
                    })
                    .ToListAsync();

                var foreignByCarte = foreignDatas
                    .GroupBy(fd => fd.CarteJeuId)
                    .ToDictionary(g => g.Key, g => g.ToList());

                // Attach foreign datas to the lightweight carteJeu instances
                foreach (var cj in carteJeuxLight)
                {
                    if (foreignByCarte.TryGetValue(cj.Id, out var fds))
                        cj.ForeignDatas = fds;
                }

                // Charger les inventaireCartes pour ce batch (avec ForeignData minimal et Condition)
                var inventaireCartesParCarteJeu = await LoadInventaireCartesAsync(inventaireId, carteJeuxLight);

                // Construire les lignes de résultats pour ce batch
                var batchResults = BuildResultLines(carteJeuxLight, inventaireCartesParCarteJeu, conditionDefaultId, filtreInventaire);
                allResults.AddRange(batchResults);

                skipCards += batchSize;

                // Si on a assez de lignes, on peut arrêter
                if (allResults.Count >= targetEndIndex)
                    break;
            }

            // Appliquer la pagination sur les lignes de résultats construites
            return allResults
                .Skip(targetStartIndex)
                .Take(pageSize)
                .ToList();
        }

        private async Task<Dictionary<int, List<InventaireCarte>>> LoadInventaireCartesAsync(int inventaireId, List<CarteJeu> carteJeux)
        {
            var carteJeuIds = carteJeux.Select(cj => cj.Id).ToList();

            // Load inventaire cartes for this batch, include only necessary navigations
            var inventaireCartes = await _context.InventaireCartes
                .AsNoTracking()
                .Where(ic => ic.InventaireId == inventaireId &&
                    ic.ForeignData != null &&
                    carteJeuIds.Contains(ic.ForeignData.CarteJeuId))
                .Include(ic => ic.ForeignData)
                .Include(ic => ic.Condition)
                .ToListAsync();

            return inventaireCartes
                .Where(ic => ic.ForeignData != null)
                .GroupBy(ic => ic.ForeignData!.CarteJeuId)
                .ToDictionary(g => g.Key, g => g.ToList());
        }

        private static List<InventaireCarteJeuDto> BuildResultLines(
            List<CarteJeu> carteJeux,
            Dictionary<int, List<InventaireCarte>> inventaireCartesParCarteJeu,
            int conditionDefaultId,
            string? filtreInventaire)
        {
            var results = new List<InventaireCarteJeuDto>();

            foreach (var carteJeu in carteJeux)
            {
                // foreignDataAnglaisParDefaut is chosen from the preloaded ForeignDatas collection on the lightweight CarteJeu
                var foreignDataAnglaisParDefaut = (carteJeu.ForeignDatas ?? Enumerable.Empty<ForeignData>())
                    .Where(fd => fd.Langue != null && fd.Langue.Nom == "English")
                    .OrderBy(fd => fd.NumeroCarte)
                    .FirstOrDefault();

                inventaireCartesParCarteJeu.TryGetValue(carteJeu.Id, out var inventairesCarteJeu);
                inventairesCarteJeu ??= new List<InventaireCarte>();

                // Ligne Non-Foil
                if ((carteJeu.ForeignDatas ?? Enumerable.Empty<ForeignData>()).Any(fd => fd.ANonFoil))
                {
                    var inventaireCarteNonFoil = FindBestInventaireCarte(
                        inventairesCarteJeu.Where(ic => !ic.EstFoil).ToList(),
                        foreignDataAnglaisParDefaut?.Id,
                        conditionDefaultId);

                    if (ShouldIncludeLine(inventaireCarteNonFoil, filtreInventaire))
                    {
                        results.Add(CreateDto(carteJeu, inventaireCarteNonFoil, foreignDataAnglaisParDefaut, false));
                    }
                }

                // Ligne Foil
                if ((carteJeu.ForeignDatas ?? Enumerable.Empty<ForeignData>()).Any(fd => fd.AFoil))
                {
                    var inventaireCarteFoil = FindBestInventaireCarte(
                        inventairesCarteJeu.Where(ic => ic.EstFoil).ToList(),
                        foreignDataAnglaisParDefaut?.Id,
                        conditionDefaultId);

                    if (ShouldIncludeLine(inventaireCarteFoil, filtreInventaire))
                    {
                        results.Add(CreateDto(carteJeu, inventaireCarteFoil, foreignDataAnglaisParDefaut, true));
                    }
                }
            }

            return results;
        }

        private static InventaireCarte? FindBestInventaireCarte(
            List<InventaireCarte> inventaireCartes,
            int? foreignDataParDefautId,
            int conditionDefaultId)
        {
            if (!inventaireCartes.Any())
                return null;

            if (foreignDataParDefautId.HasValue && conditionDefaultId > 0)
            {
                var match = inventaireCartes.FirstOrDefault(ic =>
                    ic.ForeignDataId == foreignDataParDefautId.Value &&
                    ic.ConditionId == conditionDefaultId);

                if (match != null)
                    return match;
            }

            return inventaireCartes.OrderByDescending(ic => ic.Id).FirstOrDefault();
        }

        private static bool ShouldIncludeLine(InventaireCarte? inventaireCarte, string? filtreInventaire)
        {
            if (string.IsNullOrWhiteSpace(filtreInventaire))
                return true;

            if (filtreInventaire.ToLowerInvariant() != "eninventaireseulement")
                return true;

            return inventaireCarte != null && inventaireCarte.Quantite > 0;
        }

        private static InventaireCarteJeuDto CreateDto(
            CarteJeu carteJeu,
            InventaireCarte? inventaireCarte,
            ForeignData? foreignDataParDefaut,
            bool estFoil)
        {
            // Déterminer la ForeignData à utiliser pour MaxClient
            // Priorité : ForeignData de l'InventaireCarte si elle existe, sinon foreignDataParDefaut
            ForeignData? foreignDataPourMaxClient = inventaireCarte?.ForeignData ?? foreignDataParDefaut;
            
            // Si pas de ForeignData trouvée, chercher une appropriée selon foil/non-foil
            if (foreignDataPourMaxClient == null && carteJeu.ForeignDatas != null)
            {
                if (estFoil)
                {
                    foreignDataPourMaxClient = carteJeu.ForeignDatas.FirstOrDefault(fd => fd.AFoil);
                }
                else
                {
                    foreignDataPourMaxClient = carteJeu.ForeignDatas.FirstOrDefault(fd => fd.ANonFoil);
                }
            }

            // Déterminer MaxClient selon estFoil
            int maxClient = 4; // Valeur par défaut
            if (foreignDataPourMaxClient != null)
            {
                maxClient = estFoil 
                    ? (foreignDataPourMaxClient.MaxClientFoil > 0 ? foreignDataPourMaxClient.MaxClientFoil : 4)
                    : (foreignDataPourMaxClient.MaxClientNonFoil > 0 ? foreignDataPourMaxClient.MaxClientNonFoil : 4);
            }

            // CarteJeu is a lightweight instance (only used for the fields required by the view)
            return new InventaireCarteJeuDto
            {
                CarteJeu = carteJeu,
                InventaireCarte = inventaireCarte,
                ForeignDatasDisponibles = (carteJeu.ForeignDatas ?? new List<ForeignData>()).ToList(),
                ForeignDataParDefaut = foreignDataParDefaut,
                EstFoil = estFoil,
                MaxClient = maxClient,
            };
        }
    }
}

