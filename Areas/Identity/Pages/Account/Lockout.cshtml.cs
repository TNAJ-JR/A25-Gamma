#nullable enable
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;

namespace Projet.Areas.Identity.Pages.Account
{
    public class LockoutModel : PageModel
    {
        /// <summary>Date/heure UTC de fin de verrouillage (optionnelle).</summary>
        public DateTimeOffset? UnlockAtUtc { get; private set; }

        /// <summary>Horodatage converti en fuseau local.</summary>
        public DateTimeOffset? UnlockAtLocal =>
            UnlockAtUtc.HasValue ? TimeZoneInfo.ConvertTime(UnlockAtUtc.Value, TimeZoneInfo.Local) : null;

        /// <summary>Adresse de support (optionnelle).</summary>
        public string? SupportEmail { get; private set; }

        /// <summary>
        /// Paramètres facultatifs: ?until=2025-01-01T12:00:00Z&support=support@exemple.com
        /// </summary>
        public IActionResult OnGet(string? until = null, string? support = null)
        {
            if (!string.IsNullOrWhiteSpace(until) &&
                DateTimeOffset.TryParse(until, out var parsed))
            {
                UnlockAtUtc = parsed;
            }

            SupportEmail = string.IsNullOrWhiteSpace(support) ? null : support;
            return Page();
        }
    }
}
