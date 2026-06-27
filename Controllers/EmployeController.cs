using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models;
using Projet.Services.Employe;
using Projet.ViewModels.Employe;
using System.Security.Claims;

namespace Projet.Controllers
{
    [Authorize(Roles = Roles.GerantPlus)]
    public class EmployeController : Controller
    {
        private readonly IEmployeService _service;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDBContext _context;
        private readonly IEmailSender _emailSender;
        private const string Domaine = "@arenedesstrateges.com";
        public EmployeController(
            IEmployeService service,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDBContext context,
            IEmailSender emailSender)
        {
            _service = service;
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
            _emailSender = emailSender;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? q, int page = 1, int pageSize = 10)
        {
            if (page < 1) page = 1;
            if (pageSize <= 0 || pageSize > 100) pageSize = 10;

            var currentUserId = _userManager.GetUserId(User) ?? string.Empty;
            var isAdmin = User.IsInRole(Roles.Admin);

            (var items, var total) = isAdmin
                ? await _service.GetUsersForAdminAsync(q, page, pageSize)
                : await _service.GetEmployesAsync(q, page, pageSize);

            var itemsList = items.Where(e => !string.Equals(e.UserId, currentUserId, StringComparison.OrdinalIgnoreCase))
                                 .ToList();

            // Ajuster le total si l'utilisateur courant est exclu
            var adjustedTotal = total;
            if (items.Count != itemsList.Count)
            {
                adjustedTotal = total - 1; // L'utilisateur courant a été exclu
            }

            var totalPages = Math.Max(1, (int)Math.Ceiling(adjustedTotal / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var vm = new EmployeIndexVM
            {
                Q = q,
                Page = page,
                PageSize = pageSize,
                Total = adjustedTotal,
                Items = itemsList
            };

            return View(vm);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new EmployeAjouterVM());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(EmployeAjouterVM vm)
        {
            if (!ModelState.IsValid) return View(vm);

            if (!string.IsNullOrWhiteSpace(vm.CourrielPersonnel) &&
               vm.CourrielPersonnel.Trim().Equals(vm.Email.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(nameof(vm.CourrielPersonnel),
                    "Le courriel personnel ne peut pas être identique au courriel professionnel.");
                return View(vm);
            }

            var currentIsAdmin = User.IsInRole(Roles.Admin);
            var selectedRole = (vm.Role ?? Roles.Employe).Trim();

            if (!currentIsAdmin && !string.Equals(selectedRole, Roles.Employe, StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(string.Empty, "Vous n'êtes pas autorisé à créer un utilisateur avec ce rôle.");
                return View(vm);
            }

            if (!string.Equals(selectedRole, Roles.Employe, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(selectedRole, Roles.Gerant, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(selectedRole, Roles.Admin, StringComparison.OrdinalIgnoreCase))
            {
                selectedRole = Roles.Employe;
            }
            if (!vm.Email.EndsWith(Domaine, StringComparison.InvariantCultureIgnoreCase))
            {
                ModelState.AddModelError(nameof(vm.Email), "Les courriels employés doivent finir par \"@arenedesstrateges.com\".");
            }

            await using var tx = await _context.Database.BeginTransactionAsync();

            try
            {
                var email = vm.Email.Trim();
                var user = new ApplicationUser
                {

                    UserName = email,
                    Email = vm.Email.Trim(),
                    Nom = vm.Nom?.Trim(),
                    Prenom = vm.Prenom?.Trim(),
                    EmailConfirmed = true
                };

                var createRes = await _userManager.CreateAsync(user, vm.MotDePasse);
                if (!createRes.Succeeded)
                {
                    foreach (var e in createRes.Errors) ModelState.AddModelError(string.Empty, e.Description);
                    return View(vm);
                }

                if (!await _roleManager.RoleExistsAsync(selectedRole))
                {
                    var roleCreate = await _roleManager.CreateAsync(new IdentityRole(selectedRole));
                    if (!roleCreate.Succeeded)
                    {
                        foreach (var r in roleCreate.Errors) ModelState.AddModelError(string.Empty, r.Description);
                        return View(vm);
                    }
                }

                var addRole = await _userManager.AddToRoleAsync(user, selectedRole);
                if (!addRole.Succeeded)
                {
                    foreach (var e in addRole.Errors) ModelState.AddModelError(string.Empty, e.Description);
                    return View(vm);
                }

                await _userManager.AddClaimAsync(user, new Claim("registered", "true"));
                await _userManager.AddClaimAsync(user, new Claim("must_change_password", "true"));

                var (paysId, provinceId) = await EnsurePaysProvinceAsync(
                    vm.PaysNom?.Trim() ?? string.Empty,
                    vm.ProvinceNom?.Trim() ?? string.Empty
                );

                var adresse = new Adresse
                {
                    Numero = vm.Numero,
                    Appartement = vm.Appartement,
                    Rue = vm.Rue.Trim(),
                    Ville = vm.Ville.Trim(),
                    CodePostal = vm.CodePostal.Trim(),
                    PaysId = paysId,
                    ProvinceId = provinceId
                };
                _context.Adresses.Add(adresse);
                await _context.SaveChangesAsync();

                var employe = new Employe
                {
                    UserId = user.Id,
                    AdresseId = adresse.Id,
                    DateEmbauche = vm.DateEmbauche ?? DateOnly.FromDateTime(DateTime.UtcNow),
                    DateFinEmploi = null,
                    CourrielPersonnel = string.IsNullOrWhiteSpace(vm.CourrielPersonnel)
                        ? null
                        : vm.CourrielPersonnel.Trim()
                };

                _context.Employes.Add(employe);
                await _context.SaveChangesAsync();

                await tx.CommitAsync();

                TempData["ToastSuccess"] =
                    "L'employé a été créé avec succès.";
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException iox)
            {
                await tx.RollbackAsync();
                ModelState.AddModelError(string.Empty, iox.Message);
                return View(vm);
            }
            catch
            {
                await tx.RollbackAsync();
                ModelState.AddModelError(string.Empty,
                    "Une erreur est survenue lors de la création. Vérifiez les informations saisies.");
                return View(vm);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var employe = await _context.Employes
                .AsNoTracking()
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employe is null) return NotFound();

            if (User.IsInRole(Roles.Gerant))
            {
                var roles = await _userManager.GetRolesAsync(employe.User);
                if (roles.Contains(Roles.Admin) || roles.Contains(Roles.Gerant))
                    return Forbid();
            }

            var vm = new EmployeEditDetailsVM
            {
                EmployeId = employe.Id,
                UserId = employe.UserId,
                Email = employe.User.Email ?? "",
                CourrielPersonnel = employe.CourrielPersonnel,
                Nom = employe.User.Nom,
                Prenom = employe.User.Prenom,
                DateEmbauche = employe.DateEmbauche,
                DateFinEmploi = employe.DateFinEmploi
            };

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, EmployeEditDetailsVM vm)
        {
            if (id != vm.EmployeId)
            {
                ModelState.AddModelError(string.Empty, "Requête invalide (identifiant incohérent).");
                return View(vm);
            }

            if (!string.IsNullOrWhiteSpace(vm.CourrielPersonnel) &&
                vm.CourrielPersonnel.Trim().Equals(vm.Email.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                ModelState.AddModelError(nameof(vm.CourrielPersonnel),
                    "Le courriel personnel ne peut pas être identique au courriel professionnel.");
                return View(vm);
            }

            var employe = await _context.Employes
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employe is null) return NotFound();

            if (User.IsInRole(Roles.Gerant))
            {
                var roles = await _userManager.GetRolesAsync(employe.User);
                if (roles.Contains(Roles.Admin) || roles.Contains(Roles.Gerant))
                    return Forbid();
            }

            if (!ModelState.IsValid)
            {
                return View(vm);
            }
            if (!vm.Email.EndsWith(Domaine, StringComparison.InvariantCultureIgnoreCase))
            {
                ModelState.AddModelError(nameof(vm.Email), $"Le courriel professionnel doit terminer par \"{Domaine}\"");
            }
            employe.User.Email = (vm.Email ?? string.Empty).Trim();
            employe.User.Nom = vm.Nom?.Trim();
            employe.User.Prenom = vm.Prenom?.Trim();
            employe.CourrielPersonnel = vm.CourrielPersonnel?.Trim();

            var updateRes = await _userManager.UpdateAsync(employe.User);
            if (!updateRes.Succeeded)
            {
                foreach (var e in updateRes.Errors) ModelState.AddModelError(string.Empty, e.Description);
                return View(vm);
            }

            employe.DateEmbauche = vm.DateEmbauche ?? employe.DateEmbauche;
            employe.DateFinEmploi = vm.DateFinEmploi;

            await _context.SaveChangesAsync();

            TempData["ToastSuccess"] = "L'employé a été modifié avec succès.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deactivate(int id)
        {
            var employe = await _context.Employes
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employe is null) return NotFound();

            var user = employe.User;

            if (User.IsInRole(Roles.Gerant))
            {
                var roles = await _userManager.GetRolesAsync(user);
                if (roles.Contains(Roles.Admin) || roles.Contains(Roles.Gerant))
                {
                    TempData["ToastError"] = "Action non autorisée.";
                    return RedirectToAction(nameof(Index));
                }
            }

            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));

            employe.DateFinEmploi = DateOnly.FromDateTime(DateTime.UtcNow);
            await _context.SaveChangesAsync();

            TempData["ToastSuccess"] = "L'employé a été désactivé.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reactivate(int id)
        {
            var employe = await _context.Employes
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employe is null) return NotFound();

            var user = employe.User;

            if (User.IsInRole(Roles.Gerant))
            {
                var roles = await _userManager.GetRolesAsync(user);
                if (roles.Contains(Roles.Admin) || roles.Contains(Roles.Gerant))
                {
                    TempData["ToastError"] = "Action non autorisée.";
                    return RedirectToAction(nameof(Index));
                }
            }

            await _userManager.SetLockoutEndDateAsync(user, null);
            employe.DateFinEmploi = null;
            await _context.SaveChangesAsync();

            TempData["ToastSuccess"] = "L'employé a été réactivé.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var employe = await _context.Employes
                .Include(e => e.User)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (employe is null) return NotFound();

            if (User.IsInRole(Roles.Gerant))
            {
                var roles = await _userManager.GetRolesAsync(employe.User);
                if (roles.Contains(Roles.Admin) || roles.Contains(Roles.Gerant))
                {
                    TempData["ToastError"] = "Action non autorisée.";
                    return RedirectToAction(nameof(Index));
                }
            }

            _context.Employes.Remove(employe);
            await _context.SaveChangesAsync();

            TempData["ToastSuccess"] = "L'employé a été supprimé.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<(int paysId, int provinceId)> EnsurePaysProvinceAsync(string paysNom, string provinceNom)
        {
            if (string.IsNullOrWhiteSpace(paysNom)) paysNom = "Inconnu";
            if (string.IsNullOrWhiteSpace(provinceNom)) provinceNom = "Inconnue";

            string Normalize(string s) => (s ?? string.Empty).Trim().ToLower();

            var paysName = Normalize(paysNom);
            var provName = Normalize(provinceNom);

            var pays = await _context.Pays
                .FirstOrDefaultAsync(p => p.Name.ToLower() == paysName);

            if (pays == null)
            {
                pays = new Pays { Name = paysNom.Trim() };
                _context.Pays.Add(pays);
                await _context.SaveChangesAsync();
            }

            var province = await _context.Provinces
                .FirstOrDefaultAsync(p => p.Name.ToLower() == provName);

            if (province == null)
            {
                province = new Province { Name = provinceNom.Trim() };
                _context.Provinces.Add(province);
                await _context.SaveChangesAsync();
            }

            return (pays.Id, province.Id);
        }
    }
}
