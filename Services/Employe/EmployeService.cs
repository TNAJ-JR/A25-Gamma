using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models;
using Projet.ViewModels.Employe;

namespace Projet.Services.Employe
{
    public class EmployeService : IEmployeService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ApplicationDBContext _context;

        private const string EmployeRole = Roles.Employe;
        private const string GerantRole = Roles.Gerant;
        private const string AdminRole = Roles.Admin;

        public EmployeService(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ApplicationDBContext context)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _context = context;
        }

        public async Task<(IReadOnlyList<EmployeListItemVM> items, int total)> GetEmployesAsync(string? q, int page, int pageSize)
        {
            var employeRoleId = await _context.Roles.AsNoTracking()
                .Where(r => r.Name == EmployeRole)
                .Select(r => r.Id)
                .FirstOrDefaultAsync();

            var query = _context.Employes
                .AsNoTracking()
                .Include(e => e.User)
                .Where(e => _context.UserRoles.Any(ur => ur.UserId == e.UserId && ur.RoleId == employeRoleId));

            if (!string.IsNullOrWhiteSpace(q))
            {
                var raw = q.Trim();
                if (int.TryParse(raw, out var idVal))
                {
                    query = query.Where(e => e.Id == idVal);
                }
                else
                {
                    var k = raw.ToLower();
                    query = query.Where(e =>
                        (e.User.Email ?? "").ToLower().Contains(k) ||
                        (e.User.UserName ?? "").ToLower().Contains(k) ||
                        (e.User.Nom ?? "").ToLower().Contains(k) ||
                        (e.User.Prenom ?? "").ToLower().Contains(k) ||
                        (e.UserId ?? "").ToLower().Contains(k)
                    );
                }
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderBy(e => e.User.Email)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(e => new EmployeListItemVM
                {
                    Id = e.Id,
                    UserId = e.UserId,
                    UserName = e.User.UserName ?? "",
                    Email = e.User.Email ?? "",
                    Nom = e.User.Nom ?? "",
                    Prenom = e.User.Prenom ?? "",
                    IsLockedOut = e.User.LockoutEnd.HasValue && e.User.LockoutEnd > DateTimeOffset.UtcNow,
                    LockoutEnd = e.User.LockoutEnd,
                    DateEmbauche = e.DateEmbauche,
                    DateFinEmploi = e.DateFinEmploi
                })
                .ToListAsync();

            return (items, total);
        }

        public async Task<(IReadOnlyList<EmployeListItemVM> items, int total)> GetUsersForAdminAsync(string? q, int page, int pageSize)
        {
            var roleIds = await _context.Roles.AsNoTracking()
                .Where(r => r.Name == EmployeRole || r.Name == GerantRole || r.Name == AdminRole)
                .Select(r => r.Id)
                .ToListAsync();

            var query = _context.Employes
                .AsNoTracking()
                .Include(e => e.User)
                .Where(e => _context.UserRoles.Any(ur => ur.UserId == e.UserId && roleIds.Contains(ur.RoleId)));

            if (!string.IsNullOrWhiteSpace(q))
            {
                var raw = q.Trim();
                if (int.TryParse(raw, out var idVal))
                {
                    query = query.Where(e => e.Id == idVal);
                }
                else
                {
                    var k = raw.ToLower();
                    query = query.Where(e =>
                        (e.User.Email ?? "").ToLower().Contains(k) ||
                        (e.User.UserName ?? "").ToLower().Contains(k) ||
                        (e.User.Nom ?? "").ToLower().Contains(k) ||
                        (e.User.Prenom ?? "").ToLower().Contains(k) ||
                        (e.UserId ?? "").ToLower().Contains(k)
                    );
                }
            }

            var total = await query.CountAsync();

            var items = await query
                .OrderBy(e => e.User.Email)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(e => new EmployeListItemVM
                {
                    Id = e.Id,
                    UserId = e.UserId,
                    UserName = e.User.UserName ?? "",
                    Email = e.User.Email ?? "",
                    Nom = e.User.Nom ?? "",
                    Prenom = e.User.Prenom ?? "",
                    IsLockedOut = e.User.LockoutEnd.HasValue && e.User.LockoutEnd > DateTimeOffset.UtcNow,
                    LockoutEnd = e.User.LockoutEnd,
                    DateEmbauche = e.DateEmbauche,
                    DateFinEmploi = e.DateFinEmploi
                })
                .ToListAsync();

            return (items, total);
        }



        public async Task<EmployeEditVM?> GetForEditAsync(string id)
        {
            var u = await _userManager.Users.FirstOrDefaultAsync(x => x.Id == id);
            if (u is null) return null;

            var inRole = await _userManager.IsInRoleAsync(u, EmployeRole);
            if (!inRole) return null;

            return new EmployeEditVM
            {
                Id = u.Id,
                Email = u.Email ?? "",
                UserName = u.UserName ?? "",
                PhoneNumber = u.PhoneNumber,
                TwoFactorEnabled = u.TwoFactorEnabled
            };
        }

        public async Task<IdentityResult> UpdateAsync(EmployeEditVM vm)
        {
            var u = await _userManager.FindByIdAsync(vm.Id);
            if (u is null) return IdentityResult.Failed(new IdentityError { Description = "Utilisateur introuvable." });

            u.Email = vm.Email;
            u.UserName = vm.UserName;
            u.PhoneNumber = vm.PhoneNumber;
            u.TwoFactorEnabled = vm.TwoFactorEnabled;

            var res1 = await _userManager.UpdateAsync(u);
            if (!res1.Succeeded) return res1;

            if (!await _userManager.IsInRoleAsync(u, EmployeRole))
            {
                var roleExists = await _roleManager.RoleExistsAsync(EmployeRole);
                if (!roleExists)
                {
                    var created = await _roleManager.CreateAsync(new IdentityRole(EmployeRole));
                    if (!created.Succeeded)
                        return IdentityResult.Failed(created.Errors.ToArray());
                }
                var addRole = await _userManager.AddToRoleAsync(u, EmployeRole);
                if (!addRole.Succeeded) return addRole;
            }
            return IdentityResult.Success;
        }

        public async Task<IdentityResult> DeleteAsync(string id, string currentUserId)
        {
            if (id == currentUserId)
                return IdentityResult.Failed(new IdentityError { Description = "Vous ne pouvez pas supprimer votre propre compte." });

            var u = await _userManager.FindByIdAsync(id);
            if (u is null)
                return IdentityResult.Failed(new IdentityError { Description = "Utilisateur introuvable." });


            var employes = await _context.Employes.Where(e => e.UserId == id).ToListAsync();
            if (employes.Count > 0)
            {
                _context.Employes.RemoveRange(employes);
                await _context.SaveChangesAsync();
            }

            return await _userManager.DeleteAsync(u);
        }
    }
}
