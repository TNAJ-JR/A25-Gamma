using Microsoft.EntityFrameworkCore;

namespace Projet.Models.Carte
{
    [Index(nameof(Nom), IsUnique = true)]
    public class Condition
    {
        public int Id { get; set; }
        public string Nom { get; set; } = "Near Mint";
    }
}
