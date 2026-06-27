using System.ComponentModel.DataAnnotations;

namespace Projet.Models
{
    public class RemboursementLigne
    {
        public int Id { get; set; }

        [Required]
        public int RemboursementId { get; set; }
        public Remboursement Remboursement { get; set; } = default!;

        [Required]
        public int CommandeLigneId { get; set; }
        public CommandeLigne CommandeLigne { get; set; } = default!;

        [Required]
        public int QuantiteRemboursee { get; set; }

        [Required]
        public int MontantRembourse { get; set; }
    }
}
