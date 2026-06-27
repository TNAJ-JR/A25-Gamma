using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Projet.Models;
using Projet.Services.Moderation;
using Projet.ViewModels.Moderation;

namespace Projet.Controllers
{
    [Authorize(Roles = Roles.GerantPlus)]
    public class ModerationController : Controller
    {
        private readonly IModerationService _service;
        private readonly UserManager<ApplicationUser> _userManager;

        public ModerationController(IModerationService service,
                                    UserManager<ApplicationUser> userManager)
        {
            _service = service;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? q, int page = 1, int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize <= 0 || pageSize > 100) pageSize = 10;

            (var items, var total) = await _service.GetClientsAsync(q, page, pageSize);

            var vm = new ModerationIndexViewModel
            {
                Q = q,
                Page = page,
                PageSize = pageSize,
                Total = total,
                Items = items.ToList()
            };

            ViewBag.BlockModel = new ModerationBlockViewModel();
            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BlockByEmail(ModerationBlockViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ToastError"] = "Courriel invalide.";
                return RedirectToAction(nameof(Index));
            }

            var currentUserId = _userManager.GetUserId(User)!;
            var (ok, error) = await _service.BlockByEmailAsync(model.Email, currentUserId);

            TempData[ok ? "ToastSuccess" : "ToastError"] =
                ok ? $"Le compte {model.Email} a été bloqué." : (error ?? "Échec du blocage.");


            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnblockByEmail(ModerationBlockViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ToastError"] = "Courriel invalide.";
                return RedirectToAction(nameof(Index));
            }

            var currentUserId = _userManager.GetUserId(User)!;
            var (ok, error) = await _service.UnblockByEmailAsync(model.Email, currentUserId);

            TempData[ok ? "ToastSuccess" : "ToastError"] =
                ok ? $"Le compte {model.Email} a été débloqué." : (error ?? "Échec du déblocage.");


            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> BlockById(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return BadRequest();

            var user = await _userManager.FindByIdAsync(id);
            if (user is null) return NotFound();

            var currentUserId = _userManager.GetUserId(User)!;
            if (currentUserId == user.Id)
            {
                TempData["ToastError"] = "Vous ne pouvez pas bloquer votre propre compte.";
                return RedirectToAction(nameof(Index));
            }

            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));

            TempData["ToastSuccess"] = $"Le compte {user.Email} a été bloqué.";

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnblockById(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return BadRequest();

            var user = await _userManager.FindByIdAsync(id);
            if (user is null) return NotFound();

            await _userManager.SetLockoutEndDateAsync(user, null);

            TempData["ToastSuccess"] = $"Le compte {user.Email} a été débloqué.";

            return RedirectToAction(nameof(Index));
        }
    }
}
