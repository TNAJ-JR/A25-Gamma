using Microsoft.EntityFrameworkCore;

namespace Projet.Models.Carte
{
    [Index(nameof(Nom), IsUnique = true)]
    public class SuperType
    {
        public int Id { get; set; }
        public string Nom { get; set; } = String.Empty;
        public ICollection<CarteJeu> Cartes { get; set; } = new List<CarteJeu>();
    }
}
