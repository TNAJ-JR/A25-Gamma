namespace Projet.Models
{
    public class Inventaire
    {
        public int Id { get; set; }
        public string Nom { get; set; } = string.Empty;
        public bool EstMagasin { get; set; }

        //Foreign Key vers Adresse
        public int AdresseId { get; set; }
        public Adresse? Adresse { get; set; }
    }
}