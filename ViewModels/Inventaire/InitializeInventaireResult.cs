namespace Projet.ViewModels.Inventaire
{
    public class InitializeInventaireResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int CardsAdded { get; set; }
        public int CardsSkipped { get; set; }
    }
}
