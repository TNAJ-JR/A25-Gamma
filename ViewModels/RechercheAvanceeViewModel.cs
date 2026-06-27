using Microsoft.AspNetCore.Mvc.Rendering;
using Projet.Models.Enums;

namespace Projet.ViewModels
{
    public class RechercheAvanceeViewModel
    {
        //Devrait ajouter en promotion
        public bool AjouterAPromotion { get; set; } = false;
        //Valeurs textuelles
        public string? Nom { get; set; }
        public string? Description { get; set; }
        public string? Artiste { get; set; }

        //Dropdown (choix multiples)
        public List<string> Langues { get; set; } = [];
        public List<SelectListItem> LanguesList { get; set; } = [];

        public List<string>? Series { get; set; } = [];
        public List<SelectListItem> SeriesList { get; set; } = [];

        public List<string>? Conditions { get; set; } = [];
        public List<SelectListItem> ConditionsList { get; set; } = [];

        public List<string>? CoutsMana { get; set; } = [];
        public List<SelectListItem> CoutsManaList { get; set; } = [];

        public List<string>? Types { get; set; } = [];
        public List<SelectListItem> TypesList { get; set; } = [];

        public List<string>? SousTypes { get; set; } = [];
        public List<SelectListItem> SousTypesList { get; set; } = [];

        public List<string>? SuperTypes { get; set; } = [];
        public List<SelectListItem> SuperTypesList { get; set; } = [];

        //Choix multiples (checkbox)
        public List<string>? Raretes { get; set; } = [];
        public List<char>? Couleurs { get; set; } = [];
        public List<string>? Finitions { get; set; } = [];

        //Valeurs numériques (AVEC opérateurs)
        public OperateurComparaison? OperateurForce { get; set; }
        public int? Force { get; set; }
        public OperateurComparaison? OperateurResistance { get; set; }
        public int? Resistance { get; set; }
        public OperateurComparaison? OperateurLoyaute { get; set; }
        public int? Loyaute { get; set; }
        public OperateurComparaison? OperateurCoutManaNormalise { get; set; }
        public int? CoutManaNormalise { get; set; }

        //Prix
        public decimal? PrixMin { get; set; }
        public decimal? PrixMax { get; set; }
        //Promotion
        public bool EstEnPromotion { get; set; }
        public int? Promotion { get; set; }
        public List<SelectListItem> PromotionsList { get; set; } = [];
    }
}
