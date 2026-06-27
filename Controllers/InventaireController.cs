using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Services;
using Projet.Services.Inventaire;
using Projet.ViewModels.Inventaire;

namespace Projet.Controllers
{
    [Authorize(Roles = "Employe,Gerant,Admin")]
    public class InventaireController : Controller
    {
        private readonly IInventaireService _inventaireService;
        private readonly ApplicationDBContext _context;
        private readonly CarteImportService _carteImportService;
        private readonly PrixImportService _prixImportService;

        public InventaireController(IInventaireService inventaireService, ApplicationDBContext context,
            CarteImportService carteImportService, PrixImportService prixImportService)
        {
            _inventaireService = inventaireService;
            _context = context;
            _carteImportService = carteImportService;
            _prixImportService = prixImportService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? nomCarte = null, string? serie = null, string? filtreInventaire = null, int page = 1, string? sortBy = null, bool sortDesc = false)
        {
            const int PAGE_SIZE = 10;

            // Admin et Gérant ont les mêmes permissions (peuvent diminuer les quantités)
            var isGerant = User.IsInRole("Gerant") || User.IsInRole("Admin");

            // Récupérer les séries disponibles (table généralement petite)
            var seriesDisponibles = await _context.Series
                .AsNoTracking()
                .Select(s => s.Nom)
                .Distinct()
                .OrderBy(nom => nom)
                .ToListAsync();

            // Récupérer les conditions disponibles (table généralement petite)
            var conditionsDisponibles = await _context.Conditions
                .AsNoTracking()
                .OrderBy(c => c.Nom)
                .Select(c => new ConditionOption
                {
                    Id = c.Id,
                    Nom = c.Nom
                })
                .ToListAsync();

            // Normaliser le filtre (par défaut "toutes")
            var filtre = string.IsNullOrWhiteSpace(filtreInventaire) ? "toutes" : filtreInventaire.ToLowerInvariant();

            // Récupérer les données de l'inventaire : toutes les CarteJeux
            var items = await _inventaireService.GetInventaireAsync(nomCarte, serie, filtre, page, PAGE_SIZE, sortBy, sortDesc);
            var totalCount = await _inventaireService.GetTotalCountAsync(nomCarte, serie, filtre, sortBy, sortDesc);

            // Trouver ou créer la condition "Near Mint" par défaut
            var conditionDefault = await _context.Conditions
                .AsNoTracking()
                .FirstOrDefaultAsync(c => c.Nom == "Near Mint");

            // Si "Near Mint" n'existe pas, utiliser la première condition disponible
            int conditionDefaultId;
            if (conditionDefault != null)
            {
                conditionDefaultId = conditionDefault.Id;
            }
            else if (conditionsDisponibles.Any())
            {
                conditionDefaultId = conditionsDisponibles.First().Id;
            }
            else
            {
                // Si aucune condition n'existe, créer "Near Mint"
                var nouvelleCondition = new Projet.Models.Carte.Condition { Nom = "Near Mint" };
                _context.Conditions.Add(nouvelleCondition);
                await _context.SaveChangesAsync();
                conditionDefaultId = nouvelleCondition.Id;
            }

            // Convertir en ViewModels
            var viewModel = new InventaireIndexViewModel
            {
                SeriesDisponibles = seriesDisponibles,
                ConditionsDisponibles = conditionsDisponibles,
                Items = items.Select(dto =>
                {
                    // Déterminer si foil ou non-foil selon le DTO
                    var estFoil = dto.EstFoil;

                    // Si InventaireCarte existe, utiliser ses valeurs, sinon utiliser les valeurs par défaut (anglais)
                    var foreignDataSelectionnee = dto.InventaireCarte?.ForeignData ?? dto.ForeignDataParDefaut;

                    // Si pas de ForeignData par défaut, trouver une ForeignData appropriée selon foil/non-foil
                    if (foreignDataSelectionnee == null && dto.ForeignDatasDisponibles.Any())
                    {
                        if (estFoil)
                        {
                            foreignDataSelectionnee = dto.ForeignDatasDisponibles.FirstOrDefault(fd => fd.AFoil && fd.Langue?.Nom == "English")
                                ?? dto.ForeignDatasDisponibles.FirstOrDefault(fd => fd.AFoil);
                        }
                        else
                        {
                            foreignDataSelectionnee = dto.ForeignDatasDisponibles.FirstOrDefault(fd => fd.ANonFoil && fd.Langue?.Nom == "English")
                                ?? dto.ForeignDatasDisponibles.FirstOrDefault(fd => fd.ANonFoil);
                        }

                        // Si toujours null, prendre la première
                        foreignDataSelectionnee ??= dto.ForeignDatasDisponibles.First();
                    }

                    return new InventaireItemViewModel
                    {
                        CarteJeuId = dto.CarteJeu.Id,
                        // Utiliser le nom de la ForeignData sélectionnée (nom original de la carte) au lieu du nom traduit de CarteJeu
                        NomCarte = foreignDataSelectionnee?.NomCarte ?? dto.CarteJeu.Nom,
                        Serie = dto.CarteJeu.Serie?.Nom ?? "N/A",
                        Rarete = dto.CarteJeu.Rarete?.Nom ?? "N/A",
                        ImageUrl = foreignDataSelectionnee?.UrlImage ?? dto.CarteJeu.UrlImage ?? dto.CarteJeu.ForeignDatas.FirstOrDefault()?.UrlImage ?? "",

                        // InventaireCarte existante (si elle existe)
                        InventaireCarteId = dto.InventaireCarte?.Id,
                        ForeignDataId = dto.InventaireCarte?.ForeignDataId ?? foreignDataSelectionnee?.Id,
                        NumeroCarte = dto.InventaireCarte?.ForeignData?.NumeroCarte ?? foreignDataSelectionnee?.NumeroCarte ?? "",
                        Langue = dto.InventaireCarte?.ForeignData?.Langue?.Nom ?? foreignDataSelectionnee?.Langue?.Nom ?? "",
                        LangueId = dto.InventaireCarte?.ForeignData?.LangueId ?? foreignDataSelectionnee?.LangueId,
                        // Utiliser la quantité de l'InventaireCarte si elle existe, sinon 0
                        Quantite = dto.InventaireCarte?.Quantite ?? 0,
                        QuantiteInitiale = dto.InventaireCarte?.Quantite ?? 0,
                        ConditionId = dto.InventaireCarte?.ConditionId ?? conditionDefaultId,
                        ConditionNom = dto.InventaireCarte?.Condition?.Nom ?? "Near Mint",
                        EstFoil = estFoil,
                        MaxClient = dto.MaxClient > 0 ? dto.MaxClient : 4,
                        MaxClientInitial = dto.MaxClient > 0 ? dto.MaxClient : 4,
                        AFoilDisponible = foreignDataSelectionnee?.AFoil ?? false,
                        ANonFoilDisponible = foreignDataSelectionnee?.ANonFoil ?? false,

                        // Liste des langues disponibles (uniques)
                        LanguesDisponibles = dto.ForeignDatasDisponibles
                            .Where(fd => fd.Langue != null)
                            .GroupBy(fd => fd.LangueId)
                            .Select(g => new LangueOption
                            {
                                LangueId = g.Key,
                                NomLangue = g.First().Langue?.Nom ?? "N/A"
                            })
                            .OrderBy(l => l.NomLangue)
                            .ToList(),

                        // Toutes les ForeignDatas disponibles pour cette CarteJeu (pour le dropdown numéro)
                        ForeignDatasDisponibles = dto.ForeignDatasDisponibles.Select(fd => new ForeignDataOption
                        {
                            ForeignDataId = fd.Id,
                            LangueId = fd.LangueId,
                            NomLangue = fd.Langue?.Nom ?? "N/A",
                            NumeroCarte = fd.NumeroCarte,
                            AFoilDisponible = fd.AFoil,
                            ANonFoilDisponible = fd.ANonFoil
                        }).OrderBy(fd => fd.NumeroCarte).ToList()
                    };
                }).ToList(),
                NomCarte = nomCarte,
                Serie = serie,
                FiltreInventaire = filtre,
                PageCourante = page,
                TotalPages = (int)Math.Ceiling((double)totalCount / PAGE_SIZE),
                TotalItems = totalCount,
                PageSize = PAGE_SIZE,
                IsGerant = isGerant,
                SortBy = sortBy ?? "nom",
                SortDesc = sortDesc
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Save(InventaireIndexViewModel model)
        {
            if (model.Items == null || model.Items.Count == 0)
            {
                return RedirectToAction(nameof(Index), new { nomCarte = model.NomCarte, serie = model.Serie, page = model.PageCourante, sortBy = model.SortBy, sortDesc = model.SortDesc });
            }

            // Admin et Gérant ont les mêmes permissions (peuvent diminuer les quantités)
            var isGerant = User.IsInRole("Gerant") || User.IsInRole("Admin");

            // Convertir les items en DTOs pour le service
            // Seulement ceux avec ForeignData sélectionnée ET qui ont une modification (quantité différente ou nouvelle création)
            var updates = model.Items
                .Where(i => i.ForeignDataId.HasValue &&
                    (i.InventaireCarteId.HasValue || i.Quantite > 0 || i.Quantite != i.QuantiteInitiale || i.MaxClient != i.MaxClientInitial))
                .Select(i => new InventaireItemUpdateDto
                {
                    CarteJeuId = i.CarteJeuId,
                    InventaireCarteId = i.InventaireCarteId,
                    ForeignDataId = i.ForeignDataId,
                    Quantite = i.Quantite,
                    QuantiteInitiale = i.QuantiteInitiale,
                    ConditionId = i.ConditionId,
                    EstFoil = i.EstFoil,
                    MaxClient = isGerant ? i.MaxClient : i.MaxClientInitial // sécurité : seuls Gérants/Admins modifient
                })
                .ToList();

            var result = await _inventaireService.SaveInventaireAsync(updates, isGerant);

            if (!result.Success)
            {
                TempData["Error"] = result.Message;
            }
            else if (result.ModificationsBloquees > 0 && result.ModificationsAppliquees == 0 && result.Creations == 0)
            {
                // Seulement des modifications bloquées, pas de succès
                TempData["Warning"] = result.Message;
            }
            else if (result.ModificationsBloquees > 0 && (result.ModificationsAppliquees > 0 || result.Creations > 0))
            {
                // Il y a des modifications bloquées MAIS aussi des modifications appliquées/créations
                TempData["Warning"] = result.Message;
                TempData["Success"] = $"{result.ModificationsAppliquees + result.Creations} modification(s) appliquée(s) avec succès";
            }
            else if (result.ModificationsAppliquees > 0 || result.Creations > 0)
            {
                // Modifications appliquées ou créations sans modifications bloquées
                TempData["Success"] = "L'inventaire a été mis à jour avec succès";
            }

            return RedirectToAction(nameof(Index), new { nomCarte = model.NomCarte, serie = model.Serie, page = model.PageCourante, sortBy = model.SortBy, sortDesc = model.SortDesc });
        }

        [HttpGet]
        public async Task<IActionResult> GetQuantiteForLangue(int inventaireCarteId, int foreignDataId, bool estFoil)
        {
            try
            {
                // Si inventaireCarteId est 0 ou null, chercher une InventaireCarte existante pour cette combinaison
                if (inventaireCarteId == 0)
                {
                    var inventaire = await _context.Inventaires
                        .OrderBy(i => i.Id)
                        .FirstOrDefaultAsync();

                    if (inventaire != null)
                    {
                        var inventaireCarteExistante = await _context.InventaireCartes
                            .Where(ic => ic.InventaireId == inventaire.Id
                                && ic.ForeignDataId == foreignDataId
                                && ic.EstFoil == estFoil)
                            .FirstOrDefaultAsync();

                        if (inventaireCarteExistante != null)
                        {
                            return Json(new
                            {
                                success = true,
                                inventaireCarteId = inventaireCarteExistante.Id,
                                quantite = inventaireCarteExistante.Quantite
                            });
                        }
                    }

                    return Json(new
                    {
                        success = true,
                        inventaireCarteId = (int?)null,
                        quantite = 0
                    });
                }

                var result = await _inventaireService.GetQuantiteForForeignDataAsync(inventaireCarteId, foreignDataId, estFoil);
                return Json(new
                {
                    success = true,
                    inventaireCarteId = result.InventaireCarteId,
                    quantite = result.Quantite
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetQuantiteForCondition(int inventaireCarteId, int foreignDataId, int conditionId, bool estFoil)
        {
            try
            {
                // Si inventaireCarteId est 0 ou null, chercher une InventaireCarte existante
                if (inventaireCarteId == 0)
                {
                    var inventaire = await _context.Inventaires
                        .OrderBy(i => i.Id)
                        .FirstOrDefaultAsync();

                    if (inventaire != null)
                    {
                        var inventaireCarteExistante = await _context.InventaireCartes
                            .Where(ic => ic.InventaireId == inventaire.Id
                                && ic.ForeignDataId == foreignDataId
                                && ic.ConditionId == conditionId
                                && ic.EstFoil == estFoil)
                            .FirstOrDefaultAsync();

                        if (inventaireCarteExistante != null)
                        {
                            return Json(new
                            {
                                success = true,
                                inventaireCarteId = inventaireCarteExistante.Id,
                                quantite = inventaireCarteExistante.Quantite
                            });
                        }
                    }

                    return Json(new
                    {
                        success = true,
                        inventaireCarteId = (int?)null,
                        quantite = 0
                    });
                }

                var result = await _inventaireService.GetQuantiteForConditionAsync(inventaireCarteId, foreignDataId, conditionId, estFoil);
                return Json(new
                {
                    success = true,
                    inventaireCarteId = result.InventaireCarteId,
                    quantite = result.Quantite
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetQuantiteForFinition(int inventaireCarteId, int foreignDataId, int conditionId, bool estFoil)
        {
            try
            {
                // Si inventaireCarteId est 0 ou null, chercher une InventaireCarte existante
                if (inventaireCarteId == 0)
                {
                    var inventaire = await _context.Inventaires
                        .OrderBy(i => i.Id)
                        .FirstOrDefaultAsync();

                    if (inventaire != null)
                    {
                        var inventaireCarteExistante = await _context.InventaireCartes
                            .Where(ic => ic.InventaireId == inventaire.Id
                                && ic.ForeignDataId == foreignDataId
                                && ic.ConditionId == conditionId
                                && ic.EstFoil == estFoil)
                            .FirstOrDefaultAsync();

                        if (inventaireCarteExistante != null)
                        {
                            return Json(new
                            {
                                success = true,
                                inventaireCarteId = inventaireCarteExistante.Id,
                                quantite = inventaireCarteExistante.Quantite,
                                foreignDataId = inventaireCarteExistante.ForeignDataId
                            });
                        }
                    }

                    return Json(new
                    {
                        success = true,
                        inventaireCarteId = (int?)null,
                        quantite = 0,
                        foreignDataId = foreignDataId
                    });
                }

                var result = await _inventaireService.GetQuantiteForFinitionAsync(inventaireCarteId, foreignDataId, conditionId, estFoil);

                // Récupérer le ForeignDataId correspondant à la nouvelle finition si disponible
                var foreignDataIdForFinition = foreignDataId;
                if (result.InventaireCarteId.HasValue)
                {
                    var inventaireCarte = await _context.InventaireCartes
                        .Include(ic => ic.ForeignData)
                        .FirstOrDefaultAsync(ic => ic.Id == result.InventaireCarteId.Value);
                    if (inventaireCarte?.ForeignData != null)
                    {
                        foreignDataIdForFinition = inventaireCarte.ForeignDataId;
                    }
                }

                return Json(new
                {
                    success = true,
                    inventaireCarteId = result.InventaireCarteId,
                    quantite = result.Quantite,
                    foreignDataId = foreignDataIdForFinition
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }
    }
}


