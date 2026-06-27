namespace Projet.ViewModels.Inventaire
{
    public class InventaireItemViewModel
    {
        // CarteJeu info
        public int CarteJeuId { get; set; }
        public string NomCarte { get; set; } = string.Empty;
        public string Serie { get; set; } = string.Empty;
        public string Rarete { get; set; } = string.Empty;
        public string? ImageUrl { get; set; } = string.Empty;
        
        // ForeignData sélectionnée (si InventaireCarte existe)
        public int? InventaireCarteId { get; set; } // Null si pas encore créé
        public int? ForeignDataId { get; set; } // ForeignData sélectionnée
        public string? NumeroCarte { get; set; } = string.Empty;
        public string? Langue { get; set; } = string.Empty;
        public int? LangueId { get; set; }
        
        // Liste des langues disponibles pour cette CarteJeu
        public List<LangueOption> LanguesDisponibles { get; set; } = new List<LangueOption>();
        
        // Liste de toutes les ForeignDatas disponibles pour cette CarteJeu (pour le dropdown numéro)
        public List<ForeignDataOption> ForeignDatasDisponibles { get; set; } = new List<ForeignDataOption>();
        
        // InventaireCarte info (si existe)
        public int Quantite { get; set; }
        public int QuantiteInitiale { get; set; } // Quantité initiale dans la base de données
        public int ConditionId { get; set; }
        public string ConditionNom { get; set; } = string.Empty;
        public bool EstFoil { get; set; }
        public bool AFoilDisponible { get; set; }
        public bool ANonFoilDisponible { get; set; }

        // Limite par client (foil ou non-foil selon la ligne)
        public int MaxClient { get; set; }
        public int MaxClientInitial { get; set; }
    }

    public class LangueOption
    {
        public int LangueId { get; set; }
        public string NomLangue { get; set; } = string.Empty;
    }

    public class ForeignDataOption
    {
        public int ForeignDataId { get; set; }
        public int LangueId { get; set; }
        public string NomLangue { get; set; } = string.Empty;
        public string NumeroCarte { get; set; } = string.Empty;
        public bool AFoilDisponible { get; set; }
        public bool ANonFoilDisponible { get; set; }
    }
}
