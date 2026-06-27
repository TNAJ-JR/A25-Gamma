using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Projet.Models
{
    [Index(nameof(Name), IsUnique = true)]
    public class Pays
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "Le pays est obligatoire")]
        [MaxLength(175, ErrorMessage = "Le pays ne peut pas faire plus de 175 charactères")]
        [Display(Name = "Pays")]
        public string Name { get; set; } = default!;

        public ICollection<Adresse> Adresses { get; set; } = new List<Adresse>();
    }
}
