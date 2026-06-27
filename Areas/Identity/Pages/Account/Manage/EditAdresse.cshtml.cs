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
    public class EditAdresseModel : PageModel
    {
        private readonly ApplicationDBContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        public EditAdresseModel(ApplicationDBContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public Adresse Adresse { get; set; } = default!;

        [BindProperty]
        public EditAdresseViewModel Input { get; set; } = default!;


        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            var adresse = await _context.Adresses
                .Include(a => a.Pays)
                .Include(a => a.Province)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (adresse == null)
            {
                return NotFound();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Forbid();
            }

            if (User.IsInRole(Roles.Client))
            {
                var client = await _context.Clients.FirstOrDefaultAsync(c => c.UserId == user.Id);
                if (client == null || adresse.ClientId != client.Id)
                    return Forbid();
            }
            else if (User.IsInRole(Roles.Employe) || User.IsInRole(Roles.Gerant) || User.IsInRole(Roles.Admin))
            {
                var employe = await _context.Employes.FirstOrDefaultAsync(e => e.UserId == user.Id);
                if (employe == null || adresse.Id != employe.AdresseId)
                    return Forbid();
            }
            else
            {
                return Forbid(); // pour tout autre r�le
            }

            Adresse = adresse;

            //Remplir le ViewModel
            Input = new EditAdresseViewModel
            {
                Id = Adresse.Id,
                Numero = Adresse.Numero,
                Rue = Adresse.Rue,
                Appartement = Adresse.Appartement,
                Description = Adresse.Description,
                Ville = Adresse.Ville,
                CodePostal = Adresse.CodePostal,
                ProvinceNom = Adresse.Province.Name,
                PaysNom = Adresse.Pays.Name
            };


            return Page();
        }

        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more information, see https://aka.ms/RazorPagesCRUD.
        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Forbid();
            }

            Adresse adresseInDb;

            if (User.IsInRole(Roles.Client))
            {
                var client = await _context.Clients.FirstOrDefaultAsync(c => c.UserId == user.Id);
                if (client == null)
                    return Forbid();

                adresseInDb = await _context.Adresses
                    .FirstAsync(a => a.Id == Input.Id && a.ClientId == client.Id);
            }
            else if (User.IsInRole(Roles.Employe) || User.IsInRole(Roles.Gerant) || User.IsInRole(Roles.Admin))
            {
                var employe = await _context.Employes.FirstOrDefaultAsync(e => e.UserId == user.Id);
                if (employe == null)
                    return Forbid();

                adresseInDb = await _context.Adresses
                    .FirstAsync(a => a.Id == Input.Id && a.Id == employe.AdresseId);
            }
            else
            {
                return Forbid();
            }

            if (adresseInDb == null)
            {
                return Forbid();
            }

            if (!ModelState.IsValid)
            {
                return Page();
            }

            //Mettre à jour les champs modifiables
            adresseInDb.Numero = Input.Numero;
            adresseInDb.Rue = Input.Rue;
            adresseInDb.Appartement = Input.Appartement;
            adresseInDb.Description = Input.Description;
            adresseInDb.Ville = Input.Ville;
            adresseInDb.CodePostal = Input.CodePostal;

            //Ajouter/mettre � jour la province et le pays
            await adresseInDb.AjoutDansProvincePaysValidationAsync(_context, Input.ProvinceNom, Input.PaysNom);

            _context.Attach(adresseInDb).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return BadRequest(ModelState);
            }

            return RedirectToPage("./Index");
        }

    }
}
