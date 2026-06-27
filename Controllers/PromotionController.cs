using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Projet.Models;
using Projet.Services.Promotion;
using Projet.ViewModels.Promotion;

namespace Projet.Controllers
{
    [Authorize(Roles = Roles.GerantPlus)]
    public class PromotionController : Controller
    {
        private readonly IPromotionService _promotionService;

        public PromotionController(IPromotionService promotionService)
        {
            _promotionService = promotionService;
        }

        public async Task<IActionResult> Index(string? q = null, int page = 1, int pageSize = 20)
        {
            var vm = await _promotionService.GetIndexAsync(q, page, pageSize);
            return View(vm);
        }

        public async Task<IActionResult> Create(int page = 1, int pageSize = 20, int id = 0, string? mode = null)
        {
            var vm = await _promotionService.BuildCreateViewModelAsync(page, pageSize, id, mode);
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PromotionCreateViewModel promotionVM, int[]? SelectedFoilIds = null, int[]? SelectedNonFoilIds = null,
            string CurrentPageForeignIdsString = "")
        {
            await _promotionService.UpdateSessionSelectionsAsync(CurrentPageForeignIdsString, SelectedFoilIds, SelectedNonFoilIds);

            if (!ModelState.IsValid)
            {
                TempData["PromotionData"] = ""; // preserve UI behavior (controller no longer stores raw session here)
                return RedirectToAction(nameof(Create), new { page = promotionVM.Page, pageSize = promotionVM.PageSize });
            }

            var (success, error) = await _promotionService.SavePromotionAsync(promotionVM);
            if (!success)
            {
                ModelState.AddModelError(nameof(promotionVM.CartesPromo), error ?? "Erreur lors de l'enregistrement");
                return RedirectToAction(nameof(Create), new { page = promotionVM.Page, pageSize = promotionVM.PageSize });
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveSelections(int page = 1, int[]? SelectedFoilIds = null, int[]? SelectedNonFoilIds = null,
            string CurrentPageForeignIdsString = "", PromotionCreateViewModel? promotionVM = null)
        {
            await _promotionService.UpdateSessionSelectionsAsync(CurrentPageForeignIdsString, SelectedFoilIds, SelectedNonFoilIds);

            var editId = HttpContext.Session.GetInt32("PromotionEditId") ?? 0;

            if (promotionVM != null || editId == 0)
            {
                HttpContext.Session.SetString("PromotionData", System.Text.Json.JsonSerializer.Serialize(promotionVM));
            }

            if (editId != 0)
            {
                var currentIds = string.IsNullOrWhiteSpace(CurrentPageForeignIdsString)
                    ? new List<int>()
                    : CurrentPageForeignIdsString.Split(',').Where(s => !string.IsNullOrWhiteSpace(s)).Select(int.Parse).ToList();

                await _promotionService.ApplyPageSelectionsToPromotionAsync(editId, currentIds, SelectedFoilIds, SelectedNonFoilIds);
            }

            return RedirectToAction(nameof(Create), new { page });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            await _promotionService.DeletePromotionAsync(id);
            return RedirectToAction("Index");
        }
    }
}
