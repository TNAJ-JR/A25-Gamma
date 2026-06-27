using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace Projet.Models
{
    public class ApplicationUser : IdentityUser
    {
        [StringLength(50)]
        public string Nom { get; set; } = string.Empty;
        [StringLength(50)]
        public string Prenom { get; set; } = string.Empty;
        public bool IsLocked { get; set; } = false;

        public virtual Panier? Panier { get; set; }


    }
}
