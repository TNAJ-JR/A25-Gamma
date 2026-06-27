using System;
using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Projet.Helpers
{
    public static class EnumExtensions
    {
        public static string GetDisplayName(this Enum enumValue)
        {
            var member = enumValue.GetType().GetMember(enumValue.ToString());

            if (member.Length == 0)
                return enumValue.ToString();

            var attr = member[0].GetCustomAttribute<DisplayAttribute>();

            return attr?.GetName() ?? enumValue.ToString();
        }
    }
}
