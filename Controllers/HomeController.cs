using Microsoft.AspNetCore.Mvc;
using Projet.Models;
using Projet.Services;
using Projet.Services.Promotion;
using Projet.ViewModels;
using Projet.ViewModels.Home;
using System.Diagnostics;
using System.Text.Json;

namespace Projet.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IPromotionService _promotionService;
        private readonly CardService _cardService;
        private readonly IWebHostEnvironment _env;

        public HomeController(ILogger<HomeController> logger, IPromotionService promotionService, CardService cardService, IWebHostEnvironment env)
        {
            _logger = logger;
            _promotionService = promotionService;
            _cardService = cardService;
            _env = env;
        }

        public IActionResult Index()
        {
            return View(new HomeIndexViewModel()
            {
                Promotions = _promotionService.GetPromotionsActive()
            });
        }
        public IActionResult Promotions()
        {
            //var vm = JsonSerializer.Deserialize<RechercheAvanceeViewModel>(HttpContext.Session.GetString("RechercheAvanceeQuery") ?? "{}");
            //vm.EstEnPromotion = true;
            //HttpContext.Session.SetString("RechercheAvanceeQuery", JsonSerializer.Serialize(vm));
            //return RedirectToAction("Index", "RechercheAvancee");
            var aujourdhui = DateOnly.FromDateTime(DateTime.Now);
            var ids = _promotionService.GetIdsActivelyInPromotion();

            var vm = new RechercheAvanceeViewModel { EstEnPromotion = true };
            HttpContext.Session.SetString("RechercheAvanceeQuery", JsonSerializer.Serialize(vm));
            HttpContext.Session.SetString("RechercheAvanceeResultIds", JsonSerializer.Serialize(ids));

            return RedirectToAction("Index", "Results", new { advanced = true });
        }
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }
        [Route("NotFound")]
        public IActionResult NotFoundPage() //NotFoundPage pour ne pas override ControllerBase.NotFound()
        {
            return View("NotFound");
        }
        public IActionResult Guide()
        {
            // Désactiver la mise en cache du navigateur
            //Si on cache le pdf et qu'il change (ou si il change de compte), on veut montrer la bonne
            Response.Headers["Cache-Control"] = "no-store, no-cache, must-revalidate, max-age=0";
            Response.Headers["Pragma"] = "no-cache";

            string? filePath = null;
            if (User.Identity?.IsAuthenticated ?? false)
            {
                if (User.IsInRole(Roles.Gerant))
                {
                    filePath = Path.Combine(_env.ContentRootPath, "pdf", "Guide_de_lutilisateur_Gerant.pdf");
                }
                if (User.IsInRole(Roles.Admin))
                {
                    filePath = Path.Combine(_env.ContentRootPath, "pdf", "Guide_de_lutilisateur_Admin.pdf");
                }
            }
            return PhysicalFile((filePath ?? Path.Combine(_env.ContentRootPath, "pdf", "Guide_de_lutilisateur_User.pdf")), "application/pdf");
        }
        //Recherche de suggestions pour l'auto-compl�tion (rechercher rapide)
        [HttpGet]
        public async Task<JsonResult> Suggest(string term)
        {
            // Récupérer toutes les suggestions (celles qui commencent par le terme et celles qui contiennent le terme)
            List<string> suggestions = await _cardService.GetSuggestionsAsync(term);
            return Json(suggestions);
        }
    }
}

