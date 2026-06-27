using System.ComponentModel.DataAnnotations;

namespace Projet.Models.Enums
{
    public enum MethodeReception
    {
        Livraison = 1,
        Cueillette = 2,
        [Display(Name = "En magasin")]
        EnMagasin = 3
    }
}
