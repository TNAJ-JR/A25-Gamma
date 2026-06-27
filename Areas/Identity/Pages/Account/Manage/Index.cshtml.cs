using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models;
using System.ComponentModel.DataAnnotations;

namespace Projet.Areas.Identity.Pages.Account.Manage
{
    public class IndexModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ApplicationDBContext _context;
        private const string Domaine = "@arenedesstrateges.com";
        public IndexModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ApplicationDBContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _context = context;
        }

        [TempData]
        public string? StatusMessage { get; set; }
        [Required(ErrorMessage = "Le prénom est obligatoire.")]
        [BindProperty]
        [Display(Name = "Prénom*")]
        public string Prenom { get; set; }
        [Required(ErrorMessage = "Le nom est obligatoire.")]
        [BindProperty]
        [Display(Name = "Nom*")]
        public string Nom { get; set; }
        [Required(ErrorMessage = "Le courriel est obligatoire.")]
        [BindProperty]
        [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", ErrorMessage = "Le format de l'adresse courriel n'est pas valide.")]
        [EmailAddress(ErrorMessage = "Le format du courriel est invalide.")]
        [Display(Name = "Courriel professionnel*")]
        public string EmailProfessionnel { get; set; } = string.Empty;

        [BindProperty]
        [RegularExpression(@"^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$", ErrorMessage = "Le format de l'adresse courriel n'est pas valide.")]
        [EmailAddress(ErrorMessage = "Le format du courriel est invalide.")]
        [StringLength(256, ErrorMessage = "Le courriel est trop long.")]
        [Display(Name = "Courriel personnel")]

        public string? CourrielPersonnel { get; set; }


        [Display(Name = "Adresse")]
        public string? AdresseNom { get; set; }
        public int? AdresseId { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound("Utilisateur introuvable.");

            await LoadAsync(user);
            return Page();
        }

        private async Task LoadAsync(ApplicationUser user)
        {
            Prenom = user.Prenom;
            Nom = user.Nom;
            EmailProfessionnel = user.Email ?? string.Empty;

            var employe = await _context.Employes
                .Include(e => e.Adresse)
                    .ThenInclude(a => a.Province)
                .Include(e => e.Adresse)
                    .ThenInclude(a => a.Pays)
                .FirstOrDefaultAsync(e => e.UserId == user.Id);

            if (employe != null)
            {
                CourrielPersonnel = employe.CourrielPersonnel;
                if (employe.Adresse != null)
                {
                    var a = employe.Adresse;
                    AdresseNom = $"{a.Appartement} {a.Numero} {a.Rue}, {a.Ville}, {a.Province.Name}, {a.Pays.Name}, {a.CodePostal}";
                    AdresseId = a.Id;

                }
            }
            else
            {
                AdresseNom = string.Empty;
                AdresseId = -1;
                CourrielPersonnel = null;
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
                return NotFound("Utilisateur introuvable.");

            var employe = await _context.Employes
                .FirstOrDefaultAsync(e => e.UserId == user.Id);
            if (employe != null)
            {
                if (!EmailProfessionnel.EndsWith(Domaine, StringComparison.InvariantCultureIgnoreCase))
                {
                    ModelState.AddModelError(nameof(EmailProfessionnel), $"Le courriel professionnel doit terminer par \"{Domaine}\"");
                }
            }

            if (!ModelState.IsValid)
            {
                await LoadAsync(user);
                return Page();
            }
            user.Prenom = Prenom;
            user.Nom = Nom;

            if (employe != null)
            {
                employe.CourrielPersonnel = string.IsNullOrWhiteSpace(CourrielPersonnel)
                    ? null
                    : CourrielPersonnel.Trim();
                employe.CourrielPersonnel = CourrielPersonnel;

            }
            await _userManager.SetEmailAsync(user, EmailProfessionnel);
            await _userManager.SetUserNameAsync(user, EmailProfessionnel);
            await _userManager.UpdateAsync(user);
            await _context.SaveChangesAsync();
            await _signInManager.RefreshSignInAsync(user);

            StatusMessage = "Votre profil a été mis à jour.";
            return RedirectToPage();
        }
    }
}
