using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Projet.Models.Carte
{
    [Index(nameof(Nom))]
    [Index(nameof(CoutManaNormalise))]
    //[Index(nameof(Description))] Pas le droit de mettre un index sur un nvarchar(max), et l'on ne veut pas le tronquer
    [Index(nameof(Force))]
    [Index(nameof(Resistance))]
    [Index(nameof(Loyaute))]
    [Index(nameof(UUID))]
    //[Index(nameof(EstFoil))]
    //[Index(nameof(Couleurs))]
    public class CarteJeu
    {
        //-------- Données de la carte --------

        public int Id { get; set; }
        [MaxLength(36)]
        public string UUID { get; set; } = string.Empty;
        [MaxLength(200)]
        public string Nom { get; set; } = string.Empty;
        public string? Description { get; set; } = string.Empty;

        [MaxLength(100)]
        public char[] Couleurs { get; set; } = [];

        public string? CoutsMana { get; set; } = string.Empty;

        public int CoutManaNormalise { get; set; }

        public int? Force { get; set; }

        public int? Resistance { get; set; }
        public int? Loyaute { get; set; }

        public int RareteId { get; set; } // Clé étrangère vers Rarete
        public virtual Rarete Rarete { get; set; } = default!; // Navigation property vers Rarete

        public int ArtisteId { get; set; } // Clé étrangère vers Artiste

        public virtual Artiste Artiste { get; set; } = default!; // Navigation property vers Artiste
        //LangueId doit pouvoir être null pour éviter le delete cascade circulaire
        public int? LangueId { get; set; } // Clé étrangère vers Langue

        public virtual Langue Langue { get; set; } = default!; // Navigation property vers Langue

        public int SerieId { get; set; } // Clé étrangère vers Serie

        public virtual Serie? Serie { get; set; } // Navigation property vers Serie

        public string? TypeComplet { get; set; } = string.Empty;

        public virtual ICollection<Type> Types { get; set; } = new List<Type>(); // Navigation property vers Type

        public virtual ICollection<SousType> SousTypes { get; set; } = new List<SousType>(); // Navigation property vers SousType

        public virtual ICollection<SuperType> SuperTypes { get; set; } = new List<SuperType>(); // Navigation property vers SuperType
        public virtual ICollection<ForeignData> ForeignDatas { get; set; } = new List<ForeignData>();

        public string? UrlImage { get; set; }
    }
}



