using System.Text.RegularExpressions;

namespace Projet.Helpers
{
    public class ManaSymbolHelper
    {
        public static string RemplacerSymbolesCoutsMana(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            var regex = new Regex(@"\{([^}]+)\}");
            return regex.Replace(text, match =>
            {
                string symbol = match.Groups[1].Value;
                string normalized = NormaliserSymbole(symbol);
                string url = $"https://svgs.scryfall.io/card-symbols/{normalized}.svg";

                return $"<img src=\"{url}\" alt=\"{symbol}\" class=\"mana-symbol\" style=\"width:20px\" title=\"{symbol}\" />";
            });
        }

        public static string RemplacerSymbolesDescription(string description)
        {
            if (string.IsNullOrEmpty(description))
                return description;

            // Remplacer les symboles de mana
            string texteAvecSymboles = RemplacerSymbolesCoutsMana(description);

            // Enlever les retours à la ligne pour l'affichage HTML
            texteAvecSymboles = texteAvecSymboles.Replace("\n", " ");

            return texteAvecSymboles;
        }

        private static string NormaliserSymbole(string symbol)
        {
            return symbol
                .Replace("/", "")           // Symboles hybrides: {W/U} -> WU
                .Replace("½", "H")          // Demi-mana: {½} -> H
                .Replace("∞", "Infinity")   // Infini: {∞} -> Infinity
                .ToUpper();                 // Toujours en majuscules
        }
    }
}
