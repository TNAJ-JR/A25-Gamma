using Projet.Models.CustomValidationAttributes;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Projet.Models
{
    public class Employe
    {


        public int Id { get; set; }

        [ForeignKey(nameof(User))]
        public string UserId { get; set; } = default!;
        public ApplicationUser User { get; set; } = default!;


        [EmailAddress(ErrorMessage = "Le courriel personnel n'est pas valide.")]
        [StringLength(256)]
        public string? CourrielPersonnel { get; set; }

        [Required]
        public DateOnly DateEmbauche { get; set; }

        [DateApres(nameof(DateEmbauche), ErrorMessage = "La date de fin d'emploi doit être postérieure à la date d'embauche.")]
        public DateOnly? DateFinEmploi { get; set; }


        [ForeignKey(nameof(Adresse))]
        public int AdresseId { get; set; }

        [Required]
        public Adresse Adresse { get; set; } = default!;
    }
}
