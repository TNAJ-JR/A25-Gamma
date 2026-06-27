using Projet.Models.Enums;
using Projet.ViewModels.Checkout;
using System.ComponentModel.DataAnnotations;

namespace Projet.ViewModels.Paiement
{
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Veuillez choisir une méthode de livraison")]
        public MethodeReception MethodeReception { get; set; }

        //Pour les dropdown (affichage)
        //Adresses enregistrées par l'utilisateur
        public List<Models.Adresse> AdressesUtilisateur { get; set; } = [];
        //Adresses des magasins (ramassage en magasin)
        public List<Models.Adresse> AdressesMagasin { get; set; } = [];

        //Adresse existante
        public int? AdresseLivraisonId { get; set; }
        //Adresse de cueillette (magasin) sélectionnée
        public int? AdresseCueilletteId { get; set; }

        //Informations du panier
        public List<CheckoutLignePanierViewModel> LignesPanier { get; set; } = [];

        //Propriété calculée
        public decimal SousTotal => LignesPanier.Sum(l => l.PrixLigne);

        //Propriétés pour commande passée en magasin
        public decimal? Tps { get; set; }
        public decimal? Tvq { get; set; }
        public decimal? Total { get; set; }

        public string? EmailClient { get; set; }
    }
}


