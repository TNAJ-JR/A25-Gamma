using Microsoft.EntityFrameworkCore;

namespace Projet.Models.Carte
{
    [Index(nameof(Nom), IsUnique = true)]
    public class Artiste
    {
        public int Id { get; set; }

        public string Nom { get; set; } = string.Empty;
    }
}
