using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models;
using Projet.ViewModels.Moderation;

namespace Projet.Services.Moderation
{
    public class ModerationService : IModerationService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ApplicationDBContext _context;

        public ModerationService(UserManager<ApplicationUser> userManager,
                                 ApplicationDBContext context)
        {
            _userManager = userManager;
            _context = context;
        }

        public async Task<(IReadOnlyList<ModerationUtilisateurItemViewModel> items, int total)> GetClientsAsync(string? q, int page, int pageSize)
        {
            var clientIds = (await _userManager.GetUsersInRoleAsync(Roles.Client))
                .Select(u => u.Id)
                .ToHashSet();

            var query = _userManager.Users.Where(u => clientIds.Contains(u.Id));

            if (!string.IsNullOrWhiteSpace(q))
            {
                var k = q.Trim().ToLower();
                query = query.Where(u =>
                    (u.Email ?? "").ToLower().Contains(k) ||
                    (u.UserName ?? "").ToLower().Contains(k) ||
                    (u.Id ?? "").ToLower().Contains(k));
            }

            var total = await query.CountAsync();

            
            var usersPage = await query
                .OrderBy(u => u.Email)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new
                {
                    u.Id,
                    u.Email,
                    u.UserName,
                    u.Nom,
                    u.Prenom,
                    u.LockoutEnd
                })
                .ToListAsync();

           
            var userIds = usersPage.Select(x => x.Id).ToList();

            
            var clientIdMap = await _context.Clients
                .Where(c => userIds.Contains(c.UserId))
                .Select(c => new { c.UserId, c.Id })
                .ToDictionaryAsync(x => x.UserId, x => (int?)x.Id);

            var items = usersPage.Select(u => new ModerationUtilisateurItemViewModel
            {
                DisplayId = clientIdMap.TryGetValue(u.Id, out var cid) ? cid : null,
                UserId = u.Id,
                Email = u.Email ?? "",
                UserName = u.UserName ?? "",
                Nom = u.Nom,
                Prenom = u.Prenom,
                IsLockedOut = u.LockoutEnd.HasValue && u.LockoutEnd > DateTimeOffset.UtcNow,
                LockoutEnd = u.LockoutEnd
            }).ToList();

            return (items, total);
        }

        public async Task<(bool ok, string? error)> BlockByEmailAsync(string email, string currentUserId)
        {
            var user = await _userManager.FindByEmailAsync(email.Trim());
            if (user is null) return (false, "Utilisateur introuvable.");

            if (user.Id == currentUserId)
                return (false, "Vous ne pouvez pas bloquer votre propre compte.");

            await _userManager.SetLockoutEnabledAsync(user, true);
            await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
            return (true, null);
        }

        public async Task<(bool ok, string? error)> UnblockByEmailAsync(string email, string currentUserId)
        {
            var user = await _userManager.FindByEmailAsync(email.Trim());
            if (user is null) return (false, "Utilisateur introuvable.");

            await _userManager.SetLockoutEndDateAsync(user, null);
            return (true, null);
        }
    }
}
