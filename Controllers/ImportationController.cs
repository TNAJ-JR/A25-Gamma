using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Projet.Data;
using Projet.Models;
using Projet.Services;
using Projet.ViewModels.Importation;
namespace Projet.Controllers
{
    [Authorize(Roles = Roles.EmployePlus)]
    public class ImportationController : Controller
    {
        private readonly ApplicationDBContext _context;
        private readonly CarteImportService _carteImportService;
        private readonly PrixImportService _prixImportService;

        public ImportationController(ApplicationDBContext context, CarteImportService carteImportService, PrixImportService prixImportService)
        {
            _context = context;
            _carteImportService = carteImportService;
            _prixImportService = prixImportService;
        }
        public IActionResult Importer()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImporterCartes(ImportationViewModel vm)
        {
            using (var stream = vm.FileImported.OpenReadStream())
            {
                //Le time est le temps que ça a pris pour process le fichier, donc cela n'inclut pas le temps que le fichier à pris pour se rendre au serveur
                var result = await _carteImportService.ImportCartesFromJsonAsync(stream);
                TimeSpan? time = result.Item1;
                if (time != null)
                {

                    int nombreCartesImportees = result.Item2;
                    if (nombreCartesImportees > 0)
                    {
                        string message;
                        if (time.Value.TotalSeconds >= 60)//>= 60 plutôt que > 59 car TotalSeconds est un chiffre fractionnel
                        {
                            message = $"Le fichier a traité {nombreCartesImportees} version(s) de carte(s) en : {time.Value.Minutes} minute(s) et {time.Value.Seconds} seconde(s)";
                        }
                        else
                        {
                            message = $"Le fichier a traité {nombreCartesImportees} version(s) de carte(s) en : {time.Value.Seconds} seconde(s)";
                        }
                        TempData["successMessage"] = message;
                        return View(nameof(Importer));
                    }
                    else
                    {
                        ModelState.AddModelError(nameof(vm.FileImported), "Nous n'avons pas trouvé de nouvelle carte à importer avec ce fichier. Avez-vous essayé d'importer deux fois le même fichier ?");
                        return View(nameof(Importer));
                    }
                }
                else
                {
                    ModelState.AddModelError(nameof(vm.FileImported), "Il y a eu une erreur en essayant d'importer les cartes de ce fichier.");
                    return View(nameof(Importer));
                }
            }
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ImporterPrix(ImportationViewModel vm)
        {
            using (var stream = vm.FileImported.OpenReadStream())
            {
                if (!_context.ForeignData.Any())
                {
                    ModelState.AddModelError(nameof(vm.FileImported), "Il n'y a aucune Carte auquel on peut mettre un prix. Veuillez en ajouter, puis revenir ici après pour ajouter leur prix.");
                    return View(nameof(Importer));
                }
                TimeSpan? time = await _prixImportService.ImportPrixFromJsonAsync(stream);
                if (time != null)
                {
                    string message;
                    if (time.Value.TotalSeconds >= 60)
                    {
                        message = $"Le fichier a été traité en : {time.Value.Minutes} minute(s) et {time.Value.Seconds} seconde(s)";
                    }
                    else
                    {
                        message = $"Le fichier a été traité en : {time.Value.Seconds} seconde(s)";
                    }
                    TempData["successMessage"] = message;
                    return View(nameof(Importer));
                }
                else
                {
                    ModelState.AddModelError(nameof(vm.FileImported), "Le fichier n'est pas valide.");
                    return View(nameof(Importer));
                }
            }
        }

    }
}
