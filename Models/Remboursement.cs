using System.ComponentModel.DataAnnotations;

namespace Projet.Models
{
    public class Remboursement
    {
        public int Id { get; set; }

        //Foreign key vers la table Commande
        public int CommandeId { get; set; }
        public Commande Commande { get; set; } = default!;

        //Foreign key vers la table Employe
        public int EmployeId { get; set; }
        public Employe Employe { get; set; } = default!;

        public int Montant { get; set; }

        [Required]
        [StringLength(500)]
        public string Raison { get; set; } = string.Empty;

        public DateTime DateRemboursement { get; set; } = DateTime.UtcNow;

        public string? StripeRefundId { get; set; }

        public ICollection<RemboursementLigne> RemboursementLignes { get; set; } = [];
    }

}
