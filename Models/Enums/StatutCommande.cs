using System.ComponentModel.DataAnnotations;

namespace Projet.Models.Enums
{
    public enum StatutCommande
    {
        [Display(Name = "En attente de traitement")]
        EnAttenteDeTraitement = 0,

        [Display(Name = "En préparation")]
        EnPreparation = 1,

        [Display(Name = "Prête au ramassage")]
        PretAuRamassage = 2,

        [Display(Name = "Complétée")]
        Completee = 3,

        [Display(Name = "En transit")]
        EnTransit = 4,

        [Display(Name = "Remboursée partiellement")]
        RembourseePartiellement = 5,

        [Display(Name = "Remboursée complètement")]
        RembourseeCompletement = 6
    }
}
