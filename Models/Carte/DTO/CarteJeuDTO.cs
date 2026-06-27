#pragma warning disable CS8618 // Des valeurs null peuvent être présentes dans le DTO, elles seront gérées ultérieurement
#pragma warning disable IDE1006 // Ne pas dire une que c'est une erreur de nommer des variables avec une minuscule
namespace Projet.Models.Carte.DTO
{

    public class Rootobject
    {
        public Meta Meta { get; set; }
        public Dictionary<string, Set> Data { get; set; }
    }

    public class Meta
    {
        public string Date { get; set; }
    }

    public class Set
    {
        public DateOnly releaseDate { get; set; }
        public string block { get; set; }
        public string name { get; set; }
        public string code { get; set; }
        public Card[] cards { get; set; }
    }

    public class Card
    {
        public string? artist { get; set; }
        public string[] colors { get; set; }
        public string[] availability { get; set; }
        public bool hasFoil { get; set; }
        public bool hasNonFoil { get; set; }
        public Foreigndata[] foreignData { get; set; }
        public Identifiers identifiers { get; set; }
        public string language { get; set; }
        public string layout { get; set; }
        public string number { get; set; }
        public string? manaCost { get; set; }
        public float manaValue { get; set; }
        public string? power { get; set; }
        public string? toughness { get; set; }
        public string? loyalty { get; set; }
        public string name { get; set; }
        public string? originalText { get; set; }
        public string rarity { get; set; }
        public object[] subtypes { get; set; }
        public object[] supertypes { get; set; }
        public string? text { get; set; }
        public string type { get; set; }
        public string[] types { get; set; }
        public string[] variations { get; set; }
        public string uuid { get; set; }
    }

    public class Identifiers
    {
        public string multiverseId { get; set; }
        public string scryfallId { get; set; }
    }

    public class Foreigndata
    {
        public string language { get; set; }
        public string name { get; set; }
        public string? text { get; set; }
        public string type { get; set; }
        public Identifiers identifiers { get; set; }
        public string uuid { get; set; }
    }

}


