using Projet.ViewModels.Moderation;

namespace Projet.Services.Moderation
{
    public interface IModerationService
    {

         Task<(IReadOnlyList<ModerationUtilisateurItemViewModel> items, int total)> GetClientsAsync(string? q, int page, int pageSize);
         Task<(bool ok, string? error)> BlockByEmailAsync(string email, string currentUserId) ;
         Task<(bool ok, string? error)> UnblockByEmailAsync(string email, string currentUserId);
    }
}
