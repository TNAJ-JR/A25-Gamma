using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Projet.Models
{
    public class Panier
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(450)]
        public string UserId { get; set; } = string.Empty;

        public virtual ApplicationUser? User { get; set; }

        public virtual List<PanierLigne> Lignes { get; set; } = new();

        [NotMapped]
        public double SousTotal => Lignes?.Sum(l => l.SousTotal) ?? 0.0;

        [NotMapped]
        public int NbLignes => Lignes?.Count ?? 0;
    }
}
