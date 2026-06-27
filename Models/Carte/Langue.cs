using Microsoft.EntityFrameworkCore;

namespace Projet.Models.Carte
{
    [Index(nameof(Nom), IsUnique = true)]
    public class Langue
    { 
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public virtual ICollection<CarteJeu> CarteJeux { get; set; } = new List<CarteJeu>();
        public virtual ICollection<ForeignData> ForeignDatas { get; set; } = new List<ForeignData>();
    }
}
