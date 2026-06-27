using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models.Carte;
using Projet.Models.Enums;
using Projet.ViewModels;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Projet.Controllers
{
    public class RechercheAvanceeController : Controller
    {

        private readonly ApplicationDBContext _context;

        public RechercheAvanceeController(ApplicationDBContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var vm = await ChargerListesFiltres();

            var modelJson = HttpContext.Session.GetString("RechercheAvanceeQuery");
            //Restauration des valeurs précédemment entrées
            if (!string.IsNullOrEmpty(modelJson))
            {
                var savedModel = JsonSerializer.Deserialize<RechercheAvanceeViewModel>(modelJson);
                if (savedModel != null)
                {
                    vm.Nom = savedModel.Nom;
                    vm.Description = savedModel.Description;
                    vm.Artiste = savedModel.Artiste;
                    vm.PrixMin = savedModel.PrixMin;
                    vm.PrixMax = savedModel.PrixMax;
                    vm.Conditions = savedModel.Conditions;
                    vm.Series = savedModel.Series;
                    vm.SuperTypes = savedModel.SuperTypes;
                    vm.Types = savedModel.Types;
                    vm.SousTypes = savedModel.SousTypes;
                    vm.CoutsMana = savedModel.CoutsMana;
                    vm.Couleurs = savedModel.Couleurs;
                    vm.Finitions = savedModel.Finitions;
                    vm.Force = savedModel.Force;
                    vm.OperateurCoutManaNormalise = savedModel.OperateurCoutManaNormalise;
                    vm.CoutManaNormalise = savedModel.CoutManaNormalise;
                    vm.OperateurForce = savedModel.OperateurForce;
                    vm.Resistance = savedModel.Resistance;
                    vm.OperateurResistance = savedModel.OperateurResistance;
                    vm.Loyaute = savedModel.Loyaute;
                    vm.OperateurLoyaute = savedModel.OperateurLoyaute;
                    vm.Langues = savedModel.Langues;
                    vm.EstEnPromotion = savedModel.EstEnPromotion;
                }

            }

            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> Rechercher(RechercheAvanceeViewModel vm)
        {
            IQueryable<ForeignData> query = _context.ForeignData
                .Include(fd => fd.CarteJeu)
                    .ThenInclude(c => c.Serie)
                .Include(fd => fd.CarteJeu)
                    .ThenInclude(c => c.Types)
                .Include(fd => fd.CarteJeu)
                    .ThenInclude(c => c.SousTypes)
                .Include(fd => fd.CarteJeu)
                    .ThenInclude(c => c.SuperTypes)
                .Include(fd => fd.CarteJeu)
                    .ThenInclude(c => c.Artiste)
                .Include(fd => fd.Langue)
                .Include(fd => fd.PromotionForeignDatas)
                    .ThenInclude(pfd => pfd.Promotion)
                .AsNoTracking();

            //Filtres textuels
            if (!string.IsNullOrWhiteSpace(vm.Nom))
            {
                var pattern = $"%{vm.Nom.Trim()}%";
                query = query.Where(fd => EF.Functions.Like(EF.Functions.Collate(fd.NomCarte, "Latin1_General_CI_AI"), pattern));
            }

            if (!string.IsNullOrWhiteSpace(vm.Description))
            {
                var searchTerms = Regex.Split(vm.Description.Trim(), @"\s*,\s*|\s+")
                                      .Where(t => !string.IsNullOrWhiteSpace(t))
                                      .Select(t => t.Trim())
                                      .ToArray();

                foreach (var term in searchTerms)
                {
                    var pattern = $"%{term}%";
                    query = query.Where(fd => fd.TexteCarte != null && EF.Functions.Like(EF.Functions.Collate(fd.TexteCarte, "Latin1_General_CI_AI"), pattern));
                }
            }

            if (!string.IsNullOrWhiteSpace(vm.Artiste))
            {
                var pattern = $"%{vm.Artiste.Trim()}%";
                query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Artiste != null && EF.Functions.Like(EF.Functions.Collate(fd.CarteJeu.Artiste.Nom, "Latin1_General_CI_AI"), pattern));
            }

            // Note: Les filtres de prix seront appliqués après le calcul des prix avec promotion
            // On les appliquera en mémoire après avoir chargé les données

            //Filtres dropdown (choix multiples)
            if (vm.Conditions != null && vm.Conditions.Any())
            {
                var foreignDataIdsAvecConditions = await _context.InventaireCartes
                          .Include(ic => ic.Condition)
                          .Where(ic => ic.Condition != null && vm.Conditions.Contains(ic.Condition.Nom))
                          .Select(ic => ic.ForeignDataId)
                          .Distinct()
                          .ToListAsync();

                query = query.Where(fd => foreignDataIdsAvecConditions.Contains(fd.Id));
            }

            if (vm.Series != null && vm.Series.Count != 0)
            {
                query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Serie != null && vm.Series.Contains(fd.CarteJeu.Serie.Nom));
            }

            if (vm.Types != null && vm.Types.Any())
            {
                query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Types.Any(t => vm.Types.Contains(t.Nom)));
            }

            if (vm.SousTypes != null && vm.SousTypes.Any())
            {
                query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.SousTypes.Any(t => vm.SousTypes.Contains(t.Nom)));
            }

            if (vm.SuperTypes != null && vm.SuperTypes.Any())
            {
                query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.SuperTypes.Any(t => vm.SuperTypes.Contains(t.Nom)));
            }

            if (vm.Langues != null && vm.Langues.Any())
            {
                query = query.Where(fd => fd.Langue != null && vm.Langues.Contains(fd.Langue.Nom));
            }
            else
            {
                query = query.Where(fd => fd.Langue != null && fd.Langue.Nom.Equals("French") || fd.Langue != null && fd.Langue.Nom.Equals("English"));
            }

            //Filtres coûts en mana(Cartes avec EXACTEMENT ce coût)
            if (vm.CoutsMana != null && vm.CoutsMana.Any())
            {
                var symbolesRecherche = vm.CoutsMana.OrderBy(s => s).ToList();

                var foreignDataIds = await query
                    .Where(fd => fd.CarteJeu != null)
                    .Select(fd => new { fd.Id, fd.CarteJeu!.CoutsMana })
                    .ToListAsync();

                var idsCorrespondants = foreignDataIds
                    .Where(fd =>
                    {
                        if (string.IsNullOrWhiteSpace(fd.CoutsMana)) return false;

                        var regex = new Regex(@"\{([^}]+)\}");
                        var symbolesCarte = regex.Matches(fd.CoutsMana)
                            .Select(m => m.Value)
                            .OrderBy(s => s)
                            .ToList();

                        return symbolesCarte.SequenceEqual(symbolesRecherche);
                    })
                    .Select(fd => fd.Id)
                    .ToList();

                query = query.Where(fd => idsCorrespondants.Contains(fd.Id));
            }

            //Filtres couleurs
            if (vm.Couleurs != null && vm.Couleurs.Count != 0)
            {
                //Chercher les cartes qui correspondent EXACTEMENT aux couleurs sélectionnées (incluant les hybrides " ex : {W/U} ")
                var couleursRecherche = vm.Couleurs.OrderBy(c => c).ToList();

                var foreignDataIds = await query
                    .Where(fd => fd.CarteJeu != null)
                    .Select(fd => new { fd.Id, fd.CarteJeu!.Couleurs })
                    .ToListAsync();

                var idsCorrespondants = foreignDataIds
                    .Where(fd =>
                    {
                        var couleursCarte = fd.Couleurs.OrderBy(col => col).ToList();
                        return couleursCarte.SequenceEqual(couleursRecherche);
                    })
                    .Select(fd => fd.Id)
                    .ToList();

                query = query.Where(c => idsCorrespondants.Contains(c.Id));
            }

            //Filtres numériques avec opérateurs
            if (vm.OperateurCoutManaNormalise.HasValue && vm.CoutManaNormalise.HasValue)
            {
                switch (vm.OperateurCoutManaNormalise.Value)
                {
                    case OperateurComparaison.Egal:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.CoutManaNormalise == vm.CoutManaNormalise.Value);
                        break;
                    case OperateurComparaison.PlusGrand:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.CoutManaNormalise > vm.CoutManaNormalise.Value);
                        break;
                    case OperateurComparaison.PlusGrandOuEgal:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.CoutManaNormalise >= vm.CoutManaNormalise.Value);
                        break;
                    case OperateurComparaison.PlusPetit:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.CoutManaNormalise < vm.CoutManaNormalise.Value);
                        break;
                    case OperateurComparaison.PlusPetitOuEgal:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.CoutManaNormalise <= vm.CoutManaNormalise.Value);
                        break;
                }
            }

            if (vm.OperateurForce.HasValue && vm.Force.HasValue)
            {
                switch (vm.OperateurForce.Value)
                {
                    case OperateurComparaison.Egal:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Force == vm.Force.Value);
                        break;
                    case OperateurComparaison.PlusGrand:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Force > vm.Force.Value);
                        break;
                    case OperateurComparaison.PlusGrandOuEgal:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Force >= vm.Force.Value);
                        break;
                    case OperateurComparaison.PlusPetit:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Force < vm.Force.Value);
                        break;
                    case OperateurComparaison.PlusPetitOuEgal:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Force <= vm.Force.Value);
                        break;
                }
            }

            if (vm.OperateurResistance.HasValue && vm.Resistance.HasValue)
            {
                switch (vm.OperateurResistance.Value)
                {
                    case OperateurComparaison.Egal:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Resistance == vm.Resistance.Value);
                        break;
                    case OperateurComparaison.PlusGrand:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Resistance > vm.Resistance.Value);
                        break;
                    case OperateurComparaison.PlusGrandOuEgal:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Resistance >= vm.Resistance.Value);
                        break;
                    case OperateurComparaison.PlusPetit:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Resistance < vm.Resistance.Value);
                        break;
                    case OperateurComparaison.PlusPetitOuEgal:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Resistance <= vm.Resistance.Value);
                        break;
                }
            }

            if (vm.OperateurLoyaute.HasValue && vm.Loyaute.HasValue)
            {
                switch (vm.OperateurLoyaute.Value)
                {
                    case OperateurComparaison.Egal:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Loyaute == vm.Loyaute.Value);
                        break;
                    case OperateurComparaison.PlusGrand:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Loyaute > vm.Loyaute.Value);
                        break;
                    case OperateurComparaison.PlusGrandOuEgal:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Loyaute >= vm.Loyaute.Value);
                        break;
                    case OperateurComparaison.PlusPetit:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Loyaute < vm.Loyaute.Value);
                        break;
                    case OperateurComparaison.PlusPetitOuEgal:
                        query = query.Where(fd => fd.CarteJeu != null && fd.CarteJeu.Loyaute <= vm.Loyaute.Value);
                        break;
                }
            }
            //Filtre en promotion
            var today = DateOnly.FromDateTime(DateTime.Now);
            if (vm.EstEnPromotion)
            {
                // Only those that have at least one active promotion
                query = query.Where(fd => fd.PromotionForeignDatas
                    .Any(pfd => pfd.Promotion != null
                                && pfd.Promotion.DateDebut <= today
                                && pfd.Promotion.DateFin >= today));
            }

            // Charger les ForeignData pour calculer les prix avec promotion
            var foreignDataList = await query.ToListAsync();

            // Appliquer les filtres de prix en tenant compte des promotions actives
            if (vm.PrixMin.HasValue || vm.PrixMax.HasValue)
            {
                foreignDataList = FilterByPriceWithPromotions(foreignDataList, vm.PrixMin, vm.PrixMax, today);
            }

            if (vm.AjouterAPromotion)
            {
                List<int>? ids = new List<int>();
                var addedIds = await query.Select(fd => fd.Id).ToListAsync();
                if (vm.Promotion == null || vm.Promotion == 0)
                {
                    //Nouvelle promotion
                    HttpContext.Session.SetInt32("PromotionEditId", 0);

                    //Prendre les ids déjà en session en plus seulement pour les nouvelles promotions
                    //HttpContext.Session.TryGetValue("PromotionIds", out var bytes);
                    //if (bytes != null)
                    //{
                    //    ids = JsonSerializer.Deserialize<List<int>>(bytes) ?? new List<int>();
                    //}

                    //// Append current query result ids
                    //var addedIds = await query.Select(fd => fd.Id).ToListAsync();
                    //ids.AddRange(addedIds);
                    //ids = ids.Distinct().ToList();


                    //// Initialize default foil / non-foil selections based on availability for these ids
                    //var fds = await _context.ForeignData
                    //    .Where(fd => ids.Contains(fd.Id))
                    //    .Select(fd => new { fd.Id, fd.AFoil, fd.ANonFoil })
                    //    .ToListAsync();

                    //var defaultFoil = fds.Where(x => x.AFoil).Select(x => x.Id).Distinct().ToList();
                    //var defaultNonFoil = fds.Where(x => x.ANonFoil).Select(x => x.Id).Distinct().ToList();

                    //var persistedFoil = JsonSerializer.Deserialize<List<int>>(HttpContext.Session.GetString("PromotionSelectedFoilIds") ?? "[]")!;
                    //var persistedNonFoil = JsonSerializer.Deserialize<List<int>>(HttpContext.Session.GetString("PromotionSelectedNonFoilIds") ?? "[]")!;

                    //foreach (var idToAdd in defaultFoil.Except(persistedFoil)) persistedFoil.Add(idToAdd);
                    //foreach (var idToAdd in defaultNonFoil.Except(persistedNonFoil)) persistedNonFoil.Add(idToAdd);

                    //HttpContext.Session.SetString("PromotionSelectedFoilIds", JsonSerializer.Serialize(persistedFoil.Distinct().ToList()));
                    //HttpContext.Session.SetString("PromotionSelectedNonFoilIds", JsonSerializer.Serialize(persistedNonFoil.Distinct().ToList()));

                    //Si il n'y a pas de PromotionEditId, remplacer les ids par les nouveaux ids
                    HttpContext.Session.SetString("PromotionIds", JsonSerializer.Serialize(addedIds));
                }
                else
                {
                    HttpContext.Session.SetInt32("PromotionEditId", vm.Promotion.Value);
                    ids.AddRange(addedIds);
                    ids = ids.Distinct().ToList();
                    HttpContext.Session.SetString("PromotionIds", JsonSerializer.Serialize(ids));
                }
                return RedirectToAction("Create", "Promotion", new
                {
                    id = vm.Promotion.GetValueOrDefault(),
                    mode = vm.Promotion.HasValue ? "edit" : string.Empty
                });
            }

            HttpContext.Session.SetString("RechercheAvanceeQuery", JsonSerializer.Serialize(vm));
            HttpContext.Session.SetString("RechercheAvanceeResultIds", JsonSerializer.Serialize(foreignDataList.Select(fd => fd.Id).ToList()));

            return RedirectToAction("Index", "Results", new { advanced = true });
        }

        private List<ForeignData> FilterByPriceWithPromotions(
            List<ForeignData> foreignDataList,
            decimal? prixMin,
            decimal? prixMax,
            DateOnly today)
        {
            var filtered = new List<ForeignData>();

            foreach (var fd in foreignDataList)
            {
                bool matchesPrice = false;

                // Calculer le prix avec promotion pour foil
                if (fd.AFoil && fd.PrixFoil.HasValue)
                {
                    var maxFoilRabais = fd.PromotionForeignDatas
                        .Where(pfd => pfd.Promotion != null
                            && pfd.Promotion.DateDebut <= today
                            && pfd.Promotion.DateFin >= today
                            && pfd.InclutFoil)
                        .Select(pfd => pfd.Promotion!.Rabais)
                        .DefaultIfEmpty(0)
                        .Max();

                    var prixFoilAvecPromo = fd.PrixFoil.Value * (1 - maxFoilRabais);

                    bool foilMatches = true;
                    if (prixMin.HasValue && prixFoilAvecPromo < (double)prixMin.Value)
                        foilMatches = false;
                    if (prixMax.HasValue && prixFoilAvecPromo > (double)prixMax.Value)
                        foilMatches = false;

                    if (foilMatches)
                        matchesPrice = true;
                }

                // Calculer le prix avec promotion pour non-foil
                if (fd.ANonFoil && fd.PrixNonFoil.HasValue)
                {
                    var maxNonFoilRabais = fd.PromotionForeignDatas
                        .Where(pfd => pfd.Promotion != null
                            && pfd.Promotion.DateDebut <= today
                            && pfd.Promotion.DateFin >= today
                            && pfd.InclutNonFoil)
                        .Select(pfd => pfd.Promotion!.Rabais)
                        .DefaultIfEmpty(0)
                        .Max();

                    var prixNonFoilAvecPromo = fd.PrixNonFoil.Value * (1 - maxNonFoilRabais);

                    bool nonFoilMatches = true;
                    if (prixMin.HasValue && prixNonFoilAvecPromo < (double)prixMin.Value)
                        nonFoilMatches = false;
                    if (prixMax.HasValue && prixNonFoilAvecPromo > (double)prixMax.Value)
                        nonFoilMatches = false;

                    if (nonFoilMatches)
                        matchesPrice = true;
                }

                // Si au moins une version (foil ou non-foil) correspond au filtre de prix, inclure la carte
                if (matchesPrice)
                {
                    filtered.Add(fd);
                }
            }

            return filtered;
        }

        private async Task<RechercheAvanceeViewModel> ChargerListesFiltres()
        {
            var vm = new RechercheAvanceeViewModel();
            vm.PromotionsList = await _context.Promotions.OrderByDescending(p => p.DateFin)
                .Select(p => new SelectListItem
                {
                    Value = p.Id.ToString(),
                    Text = $"#{p.Id} {Regex.Replace(p.Texte, "<.*?>", string.Empty)}"
                })
                .ToListAsync();
            vm.ConditionsList = await _context.Conditions
                .Select(c => new SelectListItem
                {
                    Value = c.Nom,
                    Text = c.Nom
                })
                .ToListAsync();

            vm.SeriesList = await _context.Series.OrderBy(s => s.Acronyme)
                .Select(s => new SelectListItem
                {
                    Value = s.Nom,
                    Text = $"{s.Acronyme} - {s.Nom}"
                })
                .ToListAsync();

            vm.SuperTypesList = await _context.SuperTypes
                .Select(s => new SelectListItem
                {
                    Value = s.Nom,
                    Text = s.Nom
                })
                .ToListAsync();

            vm.TypesList = await _context.Types
                .Select(t => new SelectListItem
                {
                    Value = t.Nom,
                    Text = t.Nom
                })
                .ToListAsync();

            vm.SousTypesList = await _context.SousTypes
                .Select(s => new SelectListItem
                {
                    Value = s.Nom,
                    Text = s.Nom
                })
                .ToListAsync();

            vm.LanguesList = await _context.Langues
                .Select(l => new SelectListItem
                {
                    Value = l.Nom,
                    Text = l.Nom
                })
                .ToListAsync();

            vm.CoutsManaList = new List<SelectListItem>
            {
                //Couleurs
                new SelectListItem { Value = "{W}", Text = "{W} - un mana blanc" },
                new SelectListItem { Value = "{U}", Text = "{U} - un mana bleu" },
                new SelectListItem { Value = "{B}", Text = "{B} - un mana noir" },
                new SelectListItem { Value = "{R}", Text = "{R} - un mana rouge" },
                new SelectListItem { Value = "{G}", Text = "{G} - un mana vert" },
                new SelectListItem { Value = "{C}", Text = "{C} - un mana incolore" },

                //Coûts génériques
                new SelectListItem { Value = "{X}", Text = "{X} - X manas génériques" },
                new SelectListItem { Value = "{0}", Text = "{0} - zéro mana" },
                new SelectListItem { Value = "{1}", Text = "{1} - un mana générique" },
                new SelectListItem { Value = "{2}", Text = "{2} - deux manas génériques" },
                new SelectListItem { Value = "{3}", Text = "{3} - trois manas génériques" },
                new SelectListItem { Value = "{4}", Text = "{4} - quatre manas génériques" },
                new SelectListItem { Value = "{5}", Text = "{5} - cinq manas génériques" },
                new SelectListItem { Value = "{6}", Text = "{6} - six manas génériques" },
                new SelectListItem { Value = "{7}", Text = "{7} - sept manas génériques" },
                new SelectListItem { Value = "{8}", Text = "{8} - huit manas génériques" },
                new SelectListItem { Value = "{9}", Text = "{9} - neuf manas génériques" },
                new SelectListItem { Value = "{10}", Text = "{10} - dix manas génériques" },
                new SelectListItem { Value = "{11}", Text = "{11} - onze manas génériques" },
                new SelectListItem { Value = "{12}", Text = "{12} - douze manas génériques" },
                new SelectListItem { Value = "{13}", Text = "{13} - treize manas génériques" },
                new SelectListItem { Value = "{14}", Text = "{14} - quatorze manas génériques" },
                new SelectListItem { Value = "{15}", Text = "{15} - quinze manas génériques" },
                new SelectListItem { Value = "{16}", Text = "{16} - seize manas génériques" },

                //Hybrides
                new SelectListItem { Value = "{W/U}", Text = "{W/U} - un mana blanc ou bleu" },
                new SelectListItem { Value = "{W/B}", Text = "{W/B} - un mana blanc ou noir" },
                new SelectListItem { Value = "{B/R}", Text = "{B/R} - un mana noir ou rouge" },
                new SelectListItem { Value = "{B/G}", Text = "{B/G} - un mana noir ou vert" },
                new SelectListItem { Value = "{U/B}", Text = "{U/B} - un mana bleu ou noir" },
                new SelectListItem { Value = "{U/R}", Text = "{U/R} - un mana bleu ou rouge" },
                new SelectListItem { Value = "{R/G}", Text = "{R/G} - un mana rouge ou vert" },
                new SelectListItem { Value = "{R/W}", Text = "{R/W} - un mana rouge ou blanc" },
                new SelectListItem { Value = "{G/W}", Text = "{G/W} - un mana vert ou blanc" },
                new SelectListItem { Value = "{G/U}", Text = "{G/U} - un mana vert ou bleu" },

                //Hybrides Incolore/Couleur
                new SelectListItem { Value = "{C/W}", Text = "{C/W} - un mana incolore ou un mana blanc" },
                new SelectListItem { Value = "{C/U}", Text = "{C/U} - un mana incolore ou un mana bleu" },
                new SelectListItem { Value = "{C/B}", Text = "{C/B} - un mana incolore ou un mana noir" },
                new SelectListItem { Value = "{C/R}", Text = "{C/R} - un mana incolore ou un mana rouge" },
                new SelectListItem { Value = "{C/G}", Text = "{C/G} - un mana incolore ou un mana vert" },

                //Hybrides Générique/Couleur
                new SelectListItem { Value = "{2/W}", Text = "{2/W} - deux mana générique ou un mana blanc" },
                new SelectListItem { Value = "{2/U}", Text = "{2/U} - deux mana générique ou un mana bleu" },
                new SelectListItem { Value = "{2/B}", Text = "{2/B} - deux mana générique ou un mana noir" },
                new SelectListItem { Value = "{2/R}", Text = "{2/R} - deux mana générique ou un mana rouge" },
                new SelectListItem { Value = "{2/G}", Text = "{2/G} - deux mana générique ou un mana vert" },

                //Phyrexian
                new SelectListItem { Value = "{G/U/P}", Text = "{G/U/P} - un mana vert, un mana bleu, ou deux points de vie" },
                new SelectListItem { Value = "{G/W/P}", Text = "{G/W/P} - un mana vert, un mana blanc, ou deux points de vie" },
                new SelectListItem { Value = "{W/P}", Text = "{W/P} - un mana blanc ou deux points vie" },
                new SelectListItem { Value = "{U/P}", Text = "{U/P} - un mana bleu ou deux points de vie" },
                new SelectListItem { Value = "{B/P}", Text = "{B/P} - un mana noir ou deux points de vie" },
                new SelectListItem { Value = "{R/P}", Text = "{R/P} - un mana rouge ou deux points de vie" },
                new SelectListItem { Value = "{G/P}", Text = "{G/P} - un mana vert ou deux points de vie" },

                //Autres
                new SelectListItem { Value = "{S}", Text = "{S} - un mana neige" }
            };

            return vm;
        }
    }
}
