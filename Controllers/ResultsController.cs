using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models.Carte;
using Projet.ViewModels;
using Projet.ViewModels.Resultat;
using System.Text.Json;

namespace Projet.Controllers
{
    public class ResultsController : Controller
    {
        private readonly ApplicationDBContext _context;

        public ResultsController(ApplicationDBContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? q,
            bool advanced,
            string? sort = "nom",
            string? order = "asc",
            string? show = "toutes",
            int page = 1,
            int pageSize = 12)
        {
            page = Math.Max(1, page);
            pageSize = Math.Clamp(pageSize, 1, 100);
            var desc = string.Equals(order, "desc", StringComparison.OrdinalIgnoreCase);

            var idsJson = HttpContext.Session.GetString("RechercheAvanceeResultIds");

            if (!string.IsNullOrEmpty(idsJson) && string.IsNullOrEmpty(q))
            {
                advanced = true;
            }
            var sortKey = sort ?? "nom";

            List<string>? finitionsSelectionnees = null;
            List<string>? conditionsSelectionnes = null;
            decimal? prixMin = null;
            decimal? prixMax = null;

            if (advanced)
            {
                var vmJson = HttpContext.Session.GetString("RechercheAvanceeQuery");
                if (!string.IsNullOrEmpty(vmJson))
                {
                    var viewModel = JsonSerializer.Deserialize<RechercheAvanceeViewModel>(vmJson);
                    finitionsSelectionnees = viewModel?.Finitions;
                    conditionsSelectionnes = viewModel?.Conditions;
                    prixMin = viewModel?.PrixMin;
                    prixMax = viewModel?.PrixMax;
                }
            }

            bool afficherSeulementStock = string.Equals(show, "stock", StringComparison.OrdinalIgnoreCase) ||
                                          string.Equals(show, "inventaire", StringComparison.OrdinalIgnoreCase);

            //Récupérer les données de base
            IQueryable<ForeignData> query = BuildBaseQuery(q, advanced, afficherSeulementStock);
            var foreignDataList = await query.ToListAsync();

            var foreignDataIds = foreignDataList.Select(fd => fd.Id).ToList();

            var inventaire = await _context.InventaireCartes
                .Include(ic => ic.Condition)
                .Where(ic => foreignDataIds.Contains(ic.ForeignDataId))
                .ToListAsync();

            // Trouver la condition "Near Mint" pour prioriser cette condition
            var conditionNearMint = await _context.Conditions
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Nom == "Near Mint");
            var conditionNearMintId = conditionNearMint?.Id ?? 0;

            //Créer les cartes à afficher
            var displayItems = CreateDisplayItems(foreignDataList, inventaire, finitionsSelectionnees, conditionsSelectionnes, afficherSeulementStock, conditionNearMintId, prixMin, prixMax);

            displayItems = ApplySorting(displayItems, sortKey, desc, q);

            //Pagination
            var total = displayItems.Count;
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var paginatedItems = displayItems
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var vm = new ResultsIndexViewModel
            {
                Query = q,
                Sort = sortKey,
                Order = desc ? "desc" : "asc",
                Affichage = (show ?? "toutes").ToLowerInvariant(),
                TotalCount = total,
                Cartes = paginatedItems,
                Page = page,
                PageSize = pageSize,
                TotalPages = totalPages,
                IsAdvancedSearch = advanced
            };

            return View(vm);
        }

        private List<ResultItemViewModel> CreateDisplayItems(
            List<ForeignData> foreignDataList,
            List<InventaireCarte> inventaire,
            List<string>? finitionsSelectionnees,
            List<string>? conditionsSelectionnees,
            bool afficherSeulementStock,
            int conditionNearMintId = 0,
            decimal? prixMin = null,
            decimal? prixMax = null)
        {
            var displayItems = new List<ResultItemViewModel>();

            var inclutFoil = finitionsSelectionnees == null ||
                            finitionsSelectionnees.Count == 0 ||
                            finitionsSelectionnees.Contains("foil");
            var inclutNonFoil = finitionsSelectionnees == null ||
                               finitionsSelectionnees.Count == 0 ||
                               finitionsSelectionnees.Contains("nonfoil");

            bool doitFiltrerParConditions = conditionsSelectionnees != null && conditionsSelectionnees.Count > 0;


            var foreignIds = foreignDataList.Select(fd => fd.Id).ToList();
            var rabais = TrouverMeilleurRabais(foreignIds);

            foreach (var fd in foreignDataList)
            {
                var cmc = fd.CarteJeu?.CoutManaNormalise ?? 0;
                var inventaireCartes = inventaire.Where(ic => ic.ForeignDataId == fd.Id).ToList();


                rabais.TryGetValue(fd.Id, out var rabaisFd);
                double foilDiscount = rabaisFd.foilRabais;
                double nonfoilDiscount = rabaisFd.nonFoilRabais;
                int maxParClientPromotion = rabaisFd.maxParClient;
                if (maxParClientPromotion == 0)
                {
                    maxParClientPromotion = int.MaxValue;
                }
                // Version non-foil
                if (inclutNonFoil && fd.ANonFoil)
                {
                    bool ajouterNonFoil = true;

                    // Vérifier le prix seulement si on n'affiche pas uniquement le stock
                    if (!afficherSeulementStock && (!fd.PrixNonFoil.HasValue || fd.PrixNonFoil.Value <= 0))
                    {
                        ajouterNonFoil = false;
                    }

                    if (ajouterNonFoil && afficherSeulementStock)
                    {
                        var quantiteNonFoil = inventaireCartes
                            .Where(ic => !ic.EstFoil)
                            .Sum(ic => ic.Quantite);

                        ajouterNonFoil = quantiteNonFoil > 0;
                    }

                    if (ajouterNonFoil && doitFiltrerParConditions)
                    {
                        var inventaireNonFoil = inventaireCartes
                            .Where(ic => !ic.EstFoil && ic.Condition != null && conditionsSelectionnees != null && conditionsSelectionnees.Contains(ic.Condition.Nom))
                            .ToList();

                        ajouterNonFoil = inventaireNonFoil.Count > 0;
                    }

                    if (ajouterNonFoil)
                    {
                        var basePrice = fd.PrixNonFoil ?? 0;
                        var promoPrice = basePrice;
                        int pourcentage = 0;
                        if (nonfoilDiscount > 0)
                        {
                            promoPrice = Math.Round(basePrice * (1 - nonfoilDiscount), 2);
                            pourcentage = (int)Math.Round(nonfoilDiscount * 100);
                        }

                        // Filtrer par prix si des critères de prix sont spécifiés
                        bool matchesPriceFilter = true;
                        if (prixMin.HasValue && promoPrice < (double)prixMin.Value)
                            matchesPriceFilter = false;
                        if (prixMax.HasValue && promoPrice > (double)prixMax.Value)
                            matchesPriceFilter = false;

                        if (matchesPriceFilter)
                        {
                            // Trouver la meilleure InventaireCarte pour non-foil (prioriser Near Mint)
                            var inventaireNonFoil = inventaireCartes
                                .Where(ic => !ic.EstFoil && ic.Quantite > 0)
                                .OrderByDescending(ic => ic.ConditionId == conditionNearMintId)
                                .ThenBy(ic => ic.ConditionId)
                                .FirstOrDefault();

                            var quantiteDisponible = inventaireNonFoil?.Quantite ?? 0;
                            int maxClientCarte = fd.MaxClientNonFoil;
                            int maxFinal = Math.Min(maxClientCarte, maxParClientPromotion);


                            displayItems.Add(new ResultItemViewModel
                            {
                                ForeignDataId = fd.Id,
                                LangueId = fd.LangueId,
                                NomCarte = fd.NomCarte,
                                UrlImage = fd.UrlImage,
                                EstFoil = false,
                                PrixBase = basePrice,
                                Prix = promoPrice,
                                PourcentageRabais = pourcentage,
                                CoutManaNormalise = cmc,
                                InventaireCarteId = inventaireNonFoil?.Id,
                                Quantite = quantiteDisponible,
                                MaxParClient = Math.Min(maxFinal, quantiteDisponible)
                            });
                        }
                    }

                    // Version foil
                    if (inclutFoil && fd.AFoil)
                    {
                        bool ajouterFoil = true;

                        // Vérifier le prix seulement si on n'affiche pas uniquement le stock
                        if (!afficherSeulementStock && (!fd.PrixFoil.HasValue || fd.PrixFoil.Value <= 0))
                        {
                            ajouterFoil = false;
                        }

                        if (ajouterFoil && afficherSeulementStock)
                        {
                            var quantiteFoil = inventaireCartes
                                .Where(ic => ic.EstFoil)    
                                .Sum(ic => ic.Quantite);

                            ajouterFoil = quantiteFoil > 0;
                        }

                        if (ajouterFoil && doitFiltrerParConditions)
                        {
                            var inventaireFoil = inventaireCartes
                                .Where(ic => ic.EstFoil && ic.Condition != null && conditionsSelectionnees != null && conditionsSelectionnees.Contains(ic.Condition.Nom))
                                .ToList();

                            ajouterFoil = inventaireFoil.Any();
                        }

                        if (ajouterFoil)
                        {
                            var basePrice = fd.PrixFoil ?? 0;
                            var promoPrice = basePrice;
                            int pourcentage = 0;
                            if (foilDiscount > 0)
                            {
                                promoPrice = Math.Round(basePrice * (1 - foilDiscount), 2);
                                pourcentage = (int)Math.Round(foilDiscount * 100);
                            }

                            // Filtrer par prix si des critères de prix sont spécifiés
                            bool matchesPriceFilter = true;
                            if (prixMin.HasValue && promoPrice < (double)prixMin.Value)
                                matchesPriceFilter = false;
                            if (prixMax.HasValue && promoPrice > (double)prixMax.Value)
                                matchesPriceFilter = false;

                            if (matchesPriceFilter)
                            {
                                // Trouver la meilleure InventaireCarte pour foil (prioriser Near Mint)
                                var inventaireFoil = inventaireCartes
                                    .Where(ic => ic.EstFoil && ic.Quantite > 0)
                                    .OrderByDescending(ic => ic.ConditionId == conditionNearMintId)
                                    .ThenBy(ic => ic.ConditionId)
                                    .FirstOrDefault();

                                var quantiteDisponible = inventaireFoil?.Quantite ?? 0;
                                int maxClientCarte = fd.MaxClientFoil;
                                int maxFinal = Math.Min(maxClientCarte, maxParClientPromotion);

                                displayItems.Add(new ResultItemViewModel
                                {
                                    ForeignDataId = fd.Id,
                                    LangueId = fd.LangueId,
                                    NomCarte = fd.NomCarte,
                                    UrlImage = fd.UrlImage,
                                    EstFoil = true,
                                    PrixBase = basePrice,
                                    Prix = promoPrice,
                                    PourcentageRabais = pourcentage,
                                    CoutManaNormalise = cmc,
                                    InventaireCarteId = inventaireFoil?.Id,
                                    Quantite = quantiteDisponible,
                                    MaxParClient = Math.Min(maxFinal, quantiteDisponible)
                                });
                            }
                        }
                    }
                }
            }
            return displayItems;
        }

        //Donne le meilleur rabais actif pour chaque ForeignDataId
        private Dictionary<int, (double foilRabais, double nonFoilRabais, int maxParClient)> TrouverMeilleurRabais(List<int> foreignDataIds)
        {
            var result = new Dictionary<int, (double foilDiscount, double nonfoilDiscount, int maxParClient)>();
            if (foreignDataIds == null || foreignDataIds.Count == 0) return result;

            var today = DateOnly.FromDateTime(DateTime.Now);

            var rows = _context.Promotions
                .Where(p => p.DateDebut <= today && p.DateFin >= today)
                .SelectMany(p => p.PromotionForeignDatas.Select(pfd => new
                {
                    pfd.ForeignDataId,
                    p.Rabais,
                    pfd.InclutFoil,
                    pfd.InclutNonFoil,
                    p.MaxParClient
                }))
                .Where(x => foreignDataIds.Contains(x.ForeignDataId))
                .ToList();

            foreach (var g in rows.GroupBy(r => r.ForeignDataId))
            {
                double maxFoil = 0;
                double maxNonFoil = 0;
                int maxParClient = 0;
                foreach (var r in g)
                {
                    if (r.InclutFoil && r.Rabais > maxFoil)
                    {
                        maxParClient = r.MaxParClient;
                        maxFoil = r.Rabais;
                    }
                    if (r.InclutNonFoil && r.Rabais > maxNonFoil)
                    {
                        maxParClient = r.MaxParClient;
                        maxNonFoil = r.Rabais;
                    }
                }
                result[g.Key] = (maxFoil, maxNonFoil, maxParClient);
            }

            return result;
        }

        private IQueryable<ForeignData> BuildBaseQuery(string? q, bool advanced, bool afficherSeulementStock = false)
        {
            IQueryable<ForeignData> query;

            if (advanced)
            {
                // Si c'est une recherche avancée, on récupère les IDs de cartes trouvées en session
                var idsJson = HttpContext.Session.GetString("RechercheAvanceeResultIds");

                if (!string.IsNullOrEmpty(idsJson))
                {
                    var ids = JsonSerializer.Deserialize<List<int>>(idsJson);
                    query = _context.ForeignData.Where(c => ids!.Contains(c.Id));
                }
                else
                {
                    query = _context.ForeignData.Where(c => false);
                }
            }
            else
            {
                query = _context.ForeignData.AsNoTracking();

                if (!string.IsNullOrWhiteSpace(q))
                {
                    query = ApplySearchFilter(query, q.Trim());
                }

                // N'appliquer le filtre de langue QUE si on n'affiche pas seulement le stock
                if (!afficherSeulementStock)
                {
                    query = query.Where(c => c.Langue != null && (c.Langue.Nom == "French" || c.Langue.Nom == "English"));
                }
            }

            return query
                .Include(fd => fd.CarteJeu)
                .Include(fd => fd.Langue)
                .AsNoTracking();
        }

        //Méthode qui va chercher dans la BD une carte correspondant au nom envoyé dans le input de la recherche rapide
        private IQueryable<ForeignData> ApplySearchFilter(IQueryable<ForeignData> query, string searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
                return query;

            var cleanedSearch = new string(
                searchTerm
                    .ToLowerInvariant()
                    .Where(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c))
                    .ToArray()
            );

            var mots = cleanedSearch
                .Split(' ', StringSplitOptions.RemoveEmptyEntries)
                .ToList();

            if (!mots.Any())
                return query;

            foreach (var mot in mots)
            {
                var pattern = $"%{mot}%";

                query = query.Where(c =>
                    c.NomCarte != null &&
                    EF.Functions.Like(EF.Functions.Collate(
                        c.NomCarte
                            .ToLower()
                            .Replace("'", "")
                            .Replace("’", "")
                            .Replace("-", "")
                            .Replace(",", "")
                            .Replace(".", "")
                            .Replace(":", "")
                        ,
                         "Latin1_General_CI_AI"),
                        pattern
                    )
                );
            }

            return query;
        }



        private List<ResultItemViewModel> ApplySorting(List<ResultItemViewModel> items, string sortKey, bool desc, string? searchTerm = null)
        {
            return sortKey.ToLower() switch
            {
                "cmc" => desc
                    ? items.OrderByDescending(i => i.CoutManaNormalise).ThenByDescending(i => i.ForeignDataId).ToList()
                    : items.OrderBy(i => i.CoutManaNormalise).ThenBy(i => i.ForeignDataId).ToList(),

                "prix" => desc
                    ? items.OrderByDescending(i => i.Prix).ThenByDescending(i => i.ForeignDataId).ToList()
                    : items.OrderBy(i => i.Prix).ThenBy(i => i.ForeignDataId).ToList(),

                _ => SortByName(items, desc, searchTerm)
            };
        }

        private List<ResultItemViewModel> SortByName(List<ResultItemViewModel> items, bool desc, string? searchTerm)
        {
            if (string.IsNullOrWhiteSpace(searchTerm))
            {
                return desc
                    ? items.OrderByDescending(i => i.NomCarte).ThenByDescending(i => i.ForeignDataId).ToList()
                    : items.OrderBy(i => i.NomCarte).ThenBy(i => i.ForeignDataId).ToList();
            }

            var cleanedSearch = new string(
                searchTerm
                    .ToLowerInvariant()
                    .Where(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c))
                    .ToArray()
            ).Trim();

            if (desc)
            {
                return items
                    .OrderByDescending(i =>
                        i.NomCarte
                            .ToLowerInvariant()
                            .Replace("'", "")
                            .Replace("’", "")
                            .Replace("-", "")
                            .StartsWith(cleanedSearch))
                    .ThenByDescending(i => i.NomCarte)
                    .ThenByDescending(i => i.ForeignDataId)
                    .ToList();
            }
            else
            {
                return items
                    .OrderByDescending(i =>
                        i.NomCarte
                            .ToLowerInvariant()
                            .Replace("'", "")
                            .Replace("’", "")
                            .Replace("-", "")
                            .StartsWith(cleanedSearch))
                    .ThenBy(i => i.NomCarte)
                    .ThenBy(i => i.ForeignDataId)
                    .ToList();
            }
        }

    }
}