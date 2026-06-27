using System;

namespace Projet.ViewModels.Employe
{
    public class EmployeListItemVM
    {
        public required int Id { get; set; }
        public string UserId { get; set; } = string.Empty; 
        public string UserName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        public string Nom { get; set; } = string.Empty;
        public string Prenom { get; set; } = string.Empty;

        public bool IsLockedOut { get; set; }
        public DateTimeOffset? LockoutEnd { get; set; }
        public DateOnly? DateEmbauche { get; set; }
        public DateOnly? DateFinEmploi { get; set; }
    }
}
