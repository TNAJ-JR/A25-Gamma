using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Projet.Models;
using Projet.Services.Commande;

namespace Projet.Areas.Identity.Pages.Account.Manage.Commandes
{
    public class IndexModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ICommandeService _commandeService;

        public IndexModel(UserManager<ApplicationUser> userManager, ICommandeService commandeService)
        {
            _userManager = userManager;
            _commandeService = commandeService;
        }

        public List<Commande>? Commandes { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            Commandes = await _commandeService.GetUserCommandesAsync(user.Id);
            return Page();
        }
    }
}
