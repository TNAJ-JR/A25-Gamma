using Projet.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace Projet.ViewModels.Commande
{
    public class RemboursementViewModel
    {
        public int CommandeId { get; set; }
        public MethodeReception MethodeReception { get; set; }
        public StatutCommande Statut { get; set; }
        public string? DernierEmployeNom { get; set; }

        public List<LigneRemboursementViewModel> Lignes { get; set; } = new();

        [Required(ErrorMessage = "La raison du remboursement est requise.")]
        [StringLength(500, ErrorMessage = "La raison du remboursement ne peut pas dépasser 500 caractères.")]
        public string Raison { get; set; } = string.Empty;
    }
}
