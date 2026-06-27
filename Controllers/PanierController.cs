using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Extensions;
using Projet.Models;
using Projet.Services.PanierService;
using Projet.ViewModels.PanierVM;

namespace Projet.Controllers
{
    [AllowAnonymous]
    public class PanierController : Controller
    {
        private const string GUEST_SESSION_KEY = "PANIER_ANONYME";
        private const string GUEST_COUNT_COOKIE = "GUEST_CART_COUNT";

        private readonly IPanierService _panier;
        private readonly ApplicationDBContext _context;

        public PanierController(IPanierService panier, ApplicationDBContext db)
        {
            _panier = panier;
            _context = db;
        }

        [HttpGet]
        [ResponseCache(Location = ResponseCacheLocation.None, NoStore = true)]
        public async Task<IActionResult> Count()
        {
            if (!(User.Identity?.IsAuthenticated ?? false))
            {
                var p = HttpContext.Session.GetObject<Panier>(GUEST_SESSION_KEY);
                int guestCount = (p?.Lignes?.Sum(x => x.Quantite)) ?? 0;

                if (guestCount <= 0)
                {
                    Response.Cookies.Append(
                        GUEST_COUNT_COOKIE,
                        "0",
                        new CookieOptions
                        {
                            IsEssential = true,
                            HttpOnly = false,
                            Secure = false,
                            SameSite = SameSiteMode.Lax,
                            Path = "/",
                            Expires = DateTimeOffset.UtcNow.AddDays(7)
                        }
                    );

                    return Json(new { count = 0 });
                }

                return Json(new { count = guestCount });
            }

            var panier = await _panier.GetAsync();
            var totalQuantite = panier.Lignes.Sum(l => l.Quantite);
            return Json(new { count = totalQuantite });
        }


        [HttpGet]
        public async Task<IActionResult> Index(int page = 1, int pageSize = 10)
        {
            var p = await _panier.GetAsync();

            var condIds = p.Lignes.Select(l => l.ConditionId).Distinct().ToList();
            var condDict = await _context.Conditions
                .Where(c => condIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.Nom);

            var keys = p.Lignes
                .Select(l => new { l.ForeignDataId, l.EstFoil, l.ConditionId, l.Quantite })
                .Distinct()
                .ToList();

            var foreignIds = keys.Select(k => k.ForeignDataId).Distinct().ToList();
            var conditionIds = keys.Select(k => k.ConditionId).Distinct().ToList();

            var invRows = await _context.InventaireCartes
                .Where(i => foreignIds.Contains(i.ForeignDataId) && conditionIds.Contains(i.ConditionId))
                .Select(i => new { i.ForeignDataId, i.EstFoil, i.ConditionId, i.Quantite })
                .ToListAsync();

            int GetStock(int foreignDataId, bool estFoil, int conditionId)
            {
                var row = invRows.FirstOrDefault(r =>
                    r.ForeignDataId == foreignDataId &&
                    r.EstFoil == estFoil &&
                    r.ConditionId == conditionId);
                return row?.Quantite ?? 0;
            }

            const string DEFAULT_CONDITION = "Near Mint";

            var total = p.Lignes.Count;
            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;

            var lignesPage = p.Lignes
                .OrderBy(l => l.NomCarte)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var quantiteMax = new int[lignesPage.Count];
            var prixChanges = new bool[lignesPage.Count];
            var quantiteChanges = new bool[lignesPage.Count];

            var fds = await _context.ForeignData
                .Where(f => foreignIds.Contains(f.Id))
                .Select(f => new
                {
                    f.Id,
                    f.PrixFoil,
                    f.PrixNonFoil,
                    f.MaxClientNonFoil,
                    f.MaxClientFoil
                })
                .ToListAsync();

            var changement = false;
            var aujourdhui = DateOnly.FromDateTime(DateTime.Today);

            var query = _context.ForeignDataPromotion
                .Include(fdp => fdp.Promotion)
                .Where(fdp => fdp.Promotion!.DateDebut <= aujourdhui && fdp.Promotion.DateFin >= aujourdhui);

            for (int i = 0; i < lignesPage.Count; i++)
            {
                var ligne = lignesPage[i];

                var promotion = await query
                    .Where(fdp => fdp.ForeignDataId == ligne.ForeignDataId)
                    .Where(fdp => (ligne.EstFoil ? fdp.InclutFoil : fdp.InclutNonFoil))
                    .Where(fdp => fdp.Promotion!.MaxParClient >= ligne.Quantite)
                    .Select(fdp => new { fdp.Promotion!.MaxParClient, fdp.Promotion.Rabais })
                    .FirstOrDefaultAsync();

                var maxPromotion = promotion != null ? promotion.MaxParClient : int.MaxValue;

                var stock = GetStock(ligne.ForeignDataId, ligne.EstFoil, ligne.ConditionId);
                var fd = fds.First(f => f.Id == ligne.ForeignDataId);

                var prixPostRabais = (ligne.EstFoil ? fd.PrixFoil : fd.PrixNonFoil)
                                     * (1 - (promotion != null ? promotion.Rabais : 0.0));

                var maxQty = Math.Min(
                    maxPromotion,
                    Math.Min(stock, (ligne.EstFoil ? fd.MaxClientFoil : fd.MaxClientNonFoil))
                );

                quantiteMax[i] = maxQty;

                if (ligne.PrixUnitaire != prixPostRabais)
                {
                    prixChanges[i] = true;
                    changement = true;
                    ligne.PrixUnitaire = prixPostRabais!.Value;
                }

                if (ligne.Quantite > maxQty)
                {
                    quantiteChanges[i] = true;
                    changement = true;
                    ligne.Quantite = maxQty;
                }
            }

            var vm = new PanierIndexVM
            {
                SousTotal = p.SousTotal,
                TotalArticles = p.Lignes.Sum(x => x.Quantite),
                Changement = changement
            };

            for (int i = 0; i < lignesPage.Count; i++)
            {
                var ligne = lignesPage[i];

                vm.Lignes.Add(new PanierLigneVM
                {
                    LigneId = ligne.LigneId,
                    ImageUrl = ligne.UrlImage,
                    Nom = $"{ligne.NomCarte} (N° {ligne.NumeroCarte})" + (ligne.EstFoil ? " • Foil" : ""),
                    PrixUnitaire = ligne.PrixUnitaire,
                    Quantite = ligne.Quantite,
                    SousTotal = ligne.SousTotal,
                    Condition = condDict.ContainsKey(ligne.ConditionId)
                        ? condDict[ligne.ConditionId]
                        : DEFAULT_CONDITION,
                    MaxQuantite = quantiteMax[i],

                    PrixChange = prixChanges[i],
                    QuantiteChange = quantiteChanges[i]
                });
            }

            await _context.SaveChangesAsync();

            ViewData["Page"] = page;
            ViewData["PageSize"] = pageSize;
            ViewData["Total"] = total;

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            bool bloquePaiement = false;

            if (User.IsInRole(Roles.Employe) && userId != null)
            {
                var employe = await _context.Employes
                    .FirstOrDefaultAsync(e => e.UserId == userId);

                if (employe != null)
                {
                    var emailActif = User.FindFirstValue(ClaimTypes.Email);

                    if (!string.IsNullOrWhiteSpace(employe.CourrielPersonnel) &&
                        employe.CourrielPersonnel.ToLower() == emailActif?.ToLower())
                    {
                        bloquePaiement = true;
                    }
                }
            }

            ViewBag.BloquePaiementEmploye = bloquePaiement;

            return View("~/Views/PanierVue/Index.cshtml", vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ajouter(int inventaireCarteId, int quantite = 1)
        {
            try
            {
                await _panier.AddOrUpdateByInventaireIdAsync(inventaireCarteId, quantite);

                if (!(User.Identity?.IsAuthenticated ?? false))
                {
                    var p = HttpContext.Session.GetObject<Panier>(GUEST_SESSION_KEY);
                    int guestTotalQty = p?.Lignes?.Sum(x => x.Quantite) ?? 0;

                    Response.Cookies.Append(
                        GUEST_COUNT_COOKIE,
                        guestTotalQty.ToString(),
                        new CookieOptions
                        {
                            IsEssential = true,
                            HttpOnly = false,
                            Secure = false,
                            SameSite = SameSiteMode.Lax,
                            Path = "/",
                            Expires = DateTimeOffset.UtcNow.AddDays(7)
                        }
                    );

                    TempData["GuestAddedCount"] = quantite;
                }
            }
            catch (Exception ex)
            {
                TempData["PanierErreur"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantite(string ligneId, int quantite)
        {
            var p = await _panier.SetQuantiteAsync(ligneId, quantite);

            if (!(User.Identity?.IsAuthenticated ?? false))
            {
                var guestCount = p?.Lignes?.Sum(x => x.Quantite) ?? 0;
                Response.Cookies.Append(
                    GUEST_COUNT_COOKIE,
                    guestCount.ToString(),
                    new CookieOptions
                    {
                        IsEssential = true,
                        HttpOnly = false,
                        Secure = false,
                        SameSite = SameSiteMode.Lax,
                        Path = "/",
                        Expires = DateTimeOffset.UtcNow.AddDays(7)
                    }
                );
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateQuantiteAjax(string ligneId, int quantite)
        {
            var p = await _panier.SetQuantiteAsync(ligneId, quantite);
            var ligne = p.Lignes.FirstOrDefault(x => x.LigneId == ligneId);
            var rowSubtotal = ligne?.SousTotal ?? 0.0;

            if (!(User.Identity?.IsAuthenticated ?? false))
            {
                var guestCount = p?.Lignes?.Sum(x => x.Quantite) ?? 0;
                Response.Cookies.Append(
                    GUEST_COUNT_COOKIE,
                    guestCount.ToString(),
                    new CookieOptions
                    {
                        IsEssential = true,
                        HttpOnly = false,
                        Secure = false,
                        SameSite = SameSiteMode.Lax,
                        Path = "/",
                        Expires = DateTimeOffset.UtcNow.AddDays(7)
                    }
                );
            }

            return Json(new
            {
                ok = true,
                rowSubtotal,
                cartSubtotal = p.SousTotal,
                totalArticles = p.Lignes.Sum(x => x.Quantite)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Supprimer(string ligneId)
        {
            var p = await _panier.RemoveAsync(ligneId);

            if (!(User.Identity?.IsAuthenticated ?? false))
            {
                var guestCount = p?.Lignes?.Sum(x => x.Quantite) ?? 0;
                Response.Cookies.Append(
                    GUEST_COUNT_COOKIE,
                    guestCount.ToString(),
                    new CookieOptions
                    {
                        IsEssential = true,
                        HttpOnly = false,
                        Secure = false,
                        SameSite = SameSiteMode.Lax,
                        Path = "/",
                        Expires = DateTimeOffset.UtcNow.AddDays(7)
                    }
                );
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Vider()
        {
            var p = await _panier.ViderAsync();

            if (!(User.Identity?.IsAuthenticated ?? false))
            {
                Response.Cookies.Append(
                    GUEST_COUNT_COOKIE,
                    "0",
                    new CookieOptions
                    {
                        IsEssential = true,
                        HttpOnly = false,
                        Secure = false,
                        SameSite = SameSiteMode.Lax,
                        Path = "/",
                        Expires = DateTimeOffset.UtcNow.AddDays(7)
                    }
                );
            }

            return RedirectToAction(nameof(Index));
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Paiement()
        {
            await _panier.MergeAnonymousIntoUserAsync();
            return View("~/Views/PanierVue/Paiement.cshtml");
        }
    }
}
