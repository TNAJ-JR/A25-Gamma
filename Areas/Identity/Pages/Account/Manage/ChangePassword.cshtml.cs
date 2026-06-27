#nullable enable

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Projet.Models;
using System.ComponentModel.DataAnnotations;

namespace Projet.Areas.Identity.Pages.Account.Manage
{
    public class ChangePasswordModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<ChangePasswordModel> _logger;

        public ChangePasswordModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<ChangePasswordModel> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        [TempData]
        public string? StatusMessage { get; set; }

        public class InputModel
        {
            [Required(ErrorMessage = "Le mot de passe actuel est requis.")]
            [DataType(DataType.Password)]
            [Display(Name = "Mot de passe actuel")]
            public string OldPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "Le nouveau mot de passe est requis.")]
            [DataType(DataType.Password)]
            [StringLength(100, ErrorMessage = "Le {0} doit contenir entre {2} et {1} caractères.", MinimumLength = 6)]
            [Display(Name = "Nouveau mot de passe")]
            public string NewPassword { get; set; } = string.Empty;

            [Required(ErrorMessage = "La confirmation du mot de passe est requise.")]
            [Compare(nameof(NewPassword), ErrorMessage = "Le mot de passe et sa confirmation ne correspondent pas.")]
            [Display(Name = "Confirmer le nouveau mot de passe")]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user is null)
                return NotFound($"Impossible de charger l'utilisateur avec l'ID '{_userManager.GetUserId(User)}'.");

            var hasPassword = await _userManager.HasPasswordAsync(user);
            if (!hasPassword)
                return RedirectToPage("./SetPassword");

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
                return Page();

            var user = await _userManager.GetUserAsync(User);
            if (user is null)
                return NotFound($"Impossible de charger l'utilisateur avec l'ID '{_userManager.GetUserId(User)}'.");

            var changePasswordResult = await _userManager.ChangePasswordAsync(user, Input.OldPassword, Input.NewPassword);
            if (!changePasswordResult.Succeeded)
            {
                foreach (var error in changePasswordResult.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return Page();
            }

            var claims = await _userManager.GetClaimsAsync(user);
            var mustChange = claims.FirstOrDefault(c => c.Type == "must_change_password" && c.Value == "true");
            if (mustChange is not null)
            {
                await _userManager.RemoveClaimAsync(user, mustChange);
            }

            await _signInManager.RefreshSignInAsync(user);
            _logger.LogInformation("Mot de passe modifié avec succès pour l'utilisateur {UserId}.", user.Id);
            StatusMessage = "Votre mot de passe a été modifié avec succès.";

            return RedirectToPage();
        }
    }
}
