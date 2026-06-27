using Microsoft.AspNetCore.Identity;
using Projet.ViewModels.Employe;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Projet.Services.Employe
{
    public interface IEmployeService
    {
        Task<(IReadOnlyList<EmployeListItemVM> items, int total)> GetEmployesAsync(string? q, int page, int pageSize);
        Task<(IReadOnlyList<EmployeListItemVM> items, int total)> GetUsersForAdminAsync(string? q, int page, int pageSize); 
        Task<EmployeEditVM?> GetForEditAsync(string id);
        Task<IdentityResult> UpdateAsync(EmployeEditVM vm);
        Task<IdentityResult> DeleteAsync(string id, string currentUserId);
    }
}
