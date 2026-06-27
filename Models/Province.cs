using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Projet.Models
{
    [Index(nameof(Name), IsUnique = true)]
    public class Province
    {
        [Key]

        public int Id { get; set; }

        [Required(ErrorMessage = "Le pays est obligatoire")]
        [StringLength(250, ErrorMessage = "La province ne doit pas faire plus de 250 charactères")]
        [Display(Name = "Province")]
        public string Name { get; set; } = default!;

        public ICollection<Adresse> Adresses { get; set; } = new List<Adresse>();
    }
}
