using System;

namespace Projet.ViewModels.Moderation
{
    public class ModerationUtilisateurItemViewModel
    {
       
        public int? DisplayId { get; set; }

        
        public string UserId { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;

        public string? Nom { get; set; }
        public string? Prenom { get; set; }

        public bool IsLockedOut { get; set; }
        public DateTimeOffset? LockoutEnd { get; set; }

       
        public string NomComplet
        {
            get
            {
                var n = (Nom ?? "").Trim();
                var p = (Prenom ?? "").Trim();
                var s = (n + " " + p).Trim();
                return string.IsNullOrWhiteSpace(s) ? "(Nom manquant)" : s;
            }
        }
    }
}
