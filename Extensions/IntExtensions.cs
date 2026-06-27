using System.Globalization;

namespace Projet.Extensions
{
    public static class IntExtensions
    {
        public static string ToCAD(this int cents)
        {
            return (cents / 100m).ToString("C", new CultureInfo("fr-CA"));
        }
    }
}
