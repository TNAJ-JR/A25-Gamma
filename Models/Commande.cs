using Microsoft.EntityFrameworkCore;
using Projet.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Projet.Models
{
    [Index(nameof(UserId))]
    [Index(nameof(AdresseCourriel))]
    public class Commande
    {
        public int Id { get; set; }

        public string? UserId { get; set; } = string.Empty;
        public ApplicationUser? User { get; set; }

        [Required]
        public MethodeReception MethodeReception { get; set; }

        [Required]
        public StatutCommande Statut { get; set; } = StatutCommande.EnAttenteDeTraitement;

        //Adresse de ramassage ou adresse de livraison
        public int? AdresseId { get; set; }
        public Adresse? Adresse { get; set; }

        public string? ReceiptUrl { get; set; } = string.Empty;

        //Total de la facture (Taxes et frais de livraison inclus)
        [Required]
        public int MontantTotal { get; set; }

        //Taux de taxes appliqué (ex: 0.14975 pour 14.975%)
        [Required]
        public double TauxTaxes { get; set; }

        //Frais de livraison avant taxes
        public int FraisLivraison { get; set; }
         
        
        public DateTime DateCreation { get; set; } = DateTime.UtcNow;

        [Required]
        public string AdresseCourriel { get; set; } = string.Empty;

        public List<CommandeLigne> Lignes { get; set; } = new();

        public int? EmployeId { get; set; }
        public Employe? Employe { get; set; } = null!;

        public string? PaymentIntentId { get; set; } = string.Empty;

        public ICollection<Remboursement>? Remboursements { get; set; }

        public bool EstTotalementRemboursee { get; set; }

        //Sous-total avant les taxes de la commande
        [NotMapped]
        public int SousTotalAvantTaxes => Lignes.Sum(l => l.SousTotal) + FraisLivraison;

        //Montant total avec taxes avant frais de livraison
        [NotMapped]
        public int MontantTotalAvecTaxesSansFraisLivraison => Lignes.Sum(l => l.SousTotalAvecTaxes);
    }
}
