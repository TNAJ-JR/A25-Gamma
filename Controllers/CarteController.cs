using Microsoft.AspNetCore.Mvc;
using Projet.Data;
using Projet.Models.Carte;
using Projet.Services;
using Projet.ViewModels;

namespace Projet.Controllers
{
    public class CarteController : Controller
    {
        private readonly CardService _cardService;
        private readonly ApplicationDBContext _context;

        public CarteController(CardService cardService, ApplicationDBContext context)
        {
            _cardService = cardService;
            _context = context;
        }
        public IActionResult GetDetailsLangues(string composite)
        {
            if (string.IsNullOrWhiteSpace(composite))
                return NotFound();
            var parties = composite.Split(':');
            if (parties.Length != 2)
                return NotFound();
            if (!int.TryParse(parties[0], out int foreignDataId))
                return NotFound();
            bool foil = parties[1] == "1";
            return RedirectToAction(nameof(Details), new
            {
                foreignDataId,
                foil
            });
            //return Details(foreignDataId, foil);
        }
        public IActionResult Details(int foreignDataId, bool foil)
        {
            //Récupération de la carte
            var foreignData = _cardService.ObtenirForeignDataParId(foreignDataId);
            if (foreignData == null)
                return NotFound();

            bool afficherFoil = DeterminerAffichageFoil(foil, foreignData);

            if (afficherFoil && !foreignData.AFoil)
            {
                return NotFound();
            }

            if (!afficherFoil && !foreignData.ANonFoil)
            {
                return NotFound();
            }

            var inventaireCarte = _cardService.ObtenirInventaireCarte(foreignData.Id, afficherFoil);

            double basePrice = afficherFoil
                ? (foreignData.PrixFoil ?? foreignData.PrixNonFoil ?? 0.0)
                : (foreignData.PrixNonFoil ?? foreignData.PrixFoil ?? 0.0);

            // Trouver meilleur rabais applicable
            var today = DateOnly.FromDateTime(DateTime.Now);
            var promotion = _context.Promotions
                .Where(p => p.DateDebut <= today && p.DateFin >= today)
                .Where(p => p.PromotionForeignDatas.Any(pfd =>
                    pfd.ForeignDataId == foreignDataId &&
                    (afficherFoil ? pfd.InclutFoil : pfd.InclutNonFoil)))
                .Select(p => new { p.Rabais, p.MaxParClient }).OrderByDescending(p => p.Rabais).FirstOrDefault();
            var maxRabais = promotion?.Rabais ?? 0;
            var maxParClientPromotion = promotion?.MaxParClient ?? int.MaxValue;
            // Calculer prix
            double prixApres = basePrice;
            int pourcentage = 0;
            if (maxRabais > 0 && basePrice > 0)
            {
                prixApres = Math.Round(basePrice * (1.0 - maxRabais), 2);
                pourcentage = (int)Math.Round(maxRabais * 100);
            }

            var langues = _cardService.ObtenirLanguesDisponibles(foreignData.CarteJeuId, foreignData.NumeroCarte, foil);
            //Les numéros de carte dans la langue actuelle
            var numeros = _cardService.ObtenirNumerosDisponibles(foreignData.CarteJeuId, foreignData.LangueId, foil);
            //Cartes similaires
            var similarCards = _cardService.ObtenirCartesSimilaires(foreignData);
            var similarViewModels = ConstruireCartesSimilaires(similarCards, afficherFoil);

            // ViewModel principal - CORRECTION : Ajouter InventaireCarteId
            var viewModel = ConstruireViewModel(foreignData, inventaireCarte, afficherFoil, prixApres, langues, numeros, maxParClientPromotion, similarViewModels);

            viewModel.PrixBase = basePrice;
            viewModel.Prix = prixApres;
            viewModel.PourcentageRabais = pourcentage;

            return View(viewModel);
        }

        private static bool DeterminerAffichageFoil(bool? foil, ForeignData initialForeignData)
        {
            if (foil.HasValue)
                return foil.Value;

            if (initialForeignData.AFoil && !initialForeignData.ANonFoil)
                return true;

            if (!initialForeignData.AFoil && initialForeignData.ANonFoil)
                return false;

            return false;
        }

        private List<CarteDetailsViewModel> ConstruireCartesSimilaires(List<ForeignData> similarCards, bool estFoil)
        {
            if (similarCards == null || similarCards.Count == 0)
                return new List<CarteDetailsViewModel>();

            var ids = similarCards.Select(fd => fd.Id).ToList();
            var today = DateOnly.FromDateTime(DateTime.Now);

            // Query active promotions and compute best discount per foreignData id (foil / non-foil)
            var rows = _context.Promotions
                .Where(p => p.DateDebut <= today && p.DateFin >= today)
                .SelectMany(p => p.PromotionForeignDatas.Select(pfd => new
                {
                    pfd.ForeignDataId,
                    p.Rabais,
                    pfd.InclutFoil,
                    pfd.InclutNonFoil
                }))
                .Where(x => ids.Contains(x.ForeignDataId))
                .ToList();

            var discounts = new Dictionary<int, (double foilRabais, double nonFoilRabais)>();
            foreach (var g in rows.GroupBy(r => r.ForeignDataId))
            {
                double maxFoil = 0;
                double maxNonFoil = 0;
                foreach (var r in g)
                {
                    if (r.InclutFoil && r.Rabais > maxFoil) maxFoil = r.Rabais;
                    if (r.InclutNonFoil && r.Rabais > maxNonFoil) maxNonFoil = r.Rabais;
                }
                discounts[g.Key] = (maxFoil, maxNonFoil);
            }

            return similarCards.Select(fd =>
            {
                var basePrice = estFoil
                    ? (fd.PrixFoil ?? fd.PrixNonFoil ?? 0)
                    : (fd.PrixNonFoil ?? fd.PrixFoil ?? 0);

                discounts.TryGetValue(fd.Id, out var d);
                var applicableDiscount = estFoil ? d.foilRabais : d.nonFoilRabais;

                var promoPrice = basePrice;
                int pourcentage = 0;
                if (applicableDiscount > 0 && basePrice > 0)
                {
                    promoPrice = Math.Round(basePrice * (1.0 - applicableDiscount), 2);
                    pourcentage = (int)Math.Round(applicableDiscount * 100);
                }

                return new CarteDetailsViewModel
                {
                    ForeignDataId = fd.Id,
                    CarteJeuId = fd.CarteJeuId,
                    Nom = fd.NomCarte ?? fd.CarteJeu?.Nom ?? string.Empty,
                    ImageUrl = ObtenirImageUrl(fd.UrlImage, fd.CarteJeu?.UrlImage),
                    EstFoil = estFoil,
                    PrixBase = basePrice,
                    Prix = promoPrice,
                    PourcentageRabais = pourcentage,
                    LangueId = fd.LangueId
                };
            }).ToList();
        }

        private static CarteDetailsViewModel ConstruireViewModel(
            ForeignData foreignData,
            InventaireCarte? inventaireCarte,
            bool afficherFoil,
            double prix,
            List<LangueDisponible> langues,
            List<NumeroDisponible> numeros,
            int maxParClientPromotion,
            List<CarteDetailsViewModel> similarViewModels)
        {
            var carte = foreignData.CarteJeu;

            return new CarteDetailsViewModel
            {
                ForeignDataId = foreignData.Id,
                CarteJeuId = carte.Id,
                // CORRECTION ESSENTIELLE : Ajouter InventaireCarteId
                InventaireCarteId = inventaireCarte?.Id ?? 0,
                Nom = foreignData.NomCarte ?? carte.Nom,
                ImageUrl = ObtenirImageUrl(foreignData.UrlImage, carte.UrlImage),
                Description = foreignData.TexteCarte ?? carte.Description ?? string.Empty,
                Type = foreignData.TypeComplet ?? carte.TypeComplet ?? string.Empty,
                Prix = prix,
                Quantite = inventaireCarte?.Quantite ?? 0,
                MaxParClient = Math.Min(afficherFoil ? foreignData.MaxClientFoil : foreignData.MaxClientNonFoil, maxParClientPromotion),
                EstFoil = afficherFoil,
                Afoil = foreignData.AFoil,
                ANonFoil = foreignData.ANonFoil,
                Pt = FormaterPuissanceTenacite(carte.Force, carte.Resistance),
                Loyaute = carte.Loyaute,
                Cout = carte.CoutsMana ?? string.Empty,
                Serie = carte.Serie?.Nom ?? string.Empty,
                Artiste = carte.Artiste?.Nom ?? string.Empty,
                Rarete = carte.Rarete?.Nom ?? string.Empty,
                LanguesDisponibles = langues,
                LangueId = foreignData.LangueId,
                NumeroCarte = foreignData.NumeroCarte,
                NumerosDisponibles = numeros,
                Condition = inventaireCarte?.Condition?.Nom ?? string.Empty,
                CartesSimilaires = similarViewModels
            };
        }

        private static string ObtenirImageUrl(string? urlImageForeignData, string? urlImageCarte)
        {
            if (!string.IsNullOrWhiteSpace(urlImageForeignData))
                return urlImageForeignData;

            return urlImageCarte ?? string.Empty;
        }

        private static string FormaterPuissanceTenacite(int? force, int? resistance)
        {
            if (force.HasValue && resistance.HasValue && force != 0 && resistance != 0)
                return $"{force}/{resistance}";

            return string.Empty;
        }
    }
}