using Microsoft.EntityFrameworkCore;

namespace Projet.Models.Carte
{
    [Index(nameof(Acronyme), IsUnique = true)]
    [Index(nameof(DateSortie))]
    [Index(nameof(Nom), IsUnique = true)]
    public class Serie
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public string Acronyme { get; set; } = string.Empty;
        public DateOnly DateSortie { get; set; }
    }
}
