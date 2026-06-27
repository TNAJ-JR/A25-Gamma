using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Extensions;
using Projet.Models;
using Projet.ViewModels.Adresse;

namespace Projet.Areas.Identity.Pages.Account.Manage
{
    [Authorize(Roles = Roles.Client)]
    public class CreateAdresseModel : PageModel
    {
        private readonly ApplicationDBContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CreateAdresseModel(ApplicationDBContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [BindProperty]
        public CreateAdresseViewModel Input { get; set; } = default!;

        public IActionResult OnGet()
        {
            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var client = await _context.Clients
                .FirstOrDefaultAsync(c => c.UserId == user.Id);
            if (client == null)
            {
                return BadRequest("Impossible de trouver le client.");
            }

            var adresse = new Adresse
            {
                Numero = Input.Numero,
                Rue = Input.Rue,
                Appartement = Input.Appartement,
                Description = Input.Description,
                Ville = Input.Ville,
                CodePostal = Input.CodePostal.ToUpper(),
            };

            await adresse.AjoutDansProvincePaysValidationAsync(_context, Input.ProvinceNom, Input.PaysNom);

            adresse.ClientId = client.Id;
            _context.Adresses.Add(adresse);
            await _context.SaveChangesAsync();

            return RedirectToPage("./Adresses");
        }

    }
}
