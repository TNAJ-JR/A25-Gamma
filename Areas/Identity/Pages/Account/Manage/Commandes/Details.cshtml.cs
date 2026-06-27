using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models;
using Projet.Models.Enums;
using Projet.Services.Commande;

namespace Projet.Areas.Identity.Pages.Account.Manage.Commandes
{
    public class DetailsModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ICommandeService _commandeService;
        private readonly ApplicationDBContext _context;

        public DetailsModel(UserManager<ApplicationUser> userManager, ICommandeService commandeService, ApplicationDBContext context)
        {
            _userManager = userManager;
            _commandeService = commandeService;
            _context = context;
        }

        public Commande? Commande { get; set; }
        public Dictionary<int, int> QuantitesRemboursees { get; set; } = new();
        public string? AdresseString { get; set; }
        public string? TypeAdresse { get; set; }

        public async Task<IActionResult> OnGetAsync(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return NotFound();

            Commande = await _commandeService.GetCommandeByIdAsync(id);
            if (Commande == null) return NotFound();

            if (Commande.UserId != user.Id)
                return Forbid();

            if (Commande.MethodeReception == MethodeReception.Livraison ||
               Commande.MethodeReception == MethodeReception.Cueillette)
            {
                var adresse = await _context.Adresses
                    .Include(a => a.Province)
                    .Include(a => a.Pays)
                    .Where(a => a.Id == Commande.AdresseId)
                    .FirstOrDefaultAsync();

                if (adresse != null)
                {
                    string appartement = string.IsNullOrWhiteSpace(adresse.Appartement?.ToString())
                        ? ""
                        : $" - {adresse.Appartement},";

                    AdresseString =
                        $"{adresse.Numero}{appartement} {adresse.Rue}, " +
                        $"{adresse.Ville}, {adresse.Province?.Name}, {adresse.Pays?.Name}";

                    TypeAdresse = Commande.MethodeReception == MethodeReception.Livraison
                        ? "Livraison"
                        : "Ramassage en succursale";
                }
            }
            else if (Commande.MethodeReception == MethodeReception.EnMagasin)
            {
                TypeAdresse = "Achat en magasin";
            }

            foreach (var ligne in Commande.Lignes)
            {
                var quantiteRemboursee = Commande.Remboursements?
                    .SelectMany(r => r.RemboursementLignes)
                    .Where(rl => rl.CommandeLigneId == ligne.Id)
                    .Sum(rl => rl.QuantiteRemboursee) ?? 0;

                QuantitesRemboursees[ligne.Id] = quantiteRemboursee;
            }

            return Page();
        }
    }
}
