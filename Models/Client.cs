using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Projet.Models
{
    public class Client
    {
        [Key]
        public int Id { get; set; }

        //FK vers AspNetUsers
        [ForeignKey(nameof(User))]
        public string UserId { get; set; } = default!;
        public ApplicationUser User { get; set; } = default!;

        //Adresses du client
        public ICollection<Adresse> Adresses { get; set; } = new List<Adresse>();

        //Dernière adresse de livraison utilisée
        public int? DerniereAdresseLivraisonId { get; set; }
        [ForeignKey(nameof(DerniereAdresseLivraisonId))]
        public Adresse? DerniereAdresseLivraison { get; set; }
    }
}
