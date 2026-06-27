using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models;

namespace Projet.Extensions
{
    public static class AdressesExtensions
    {
        public static async Task<Adresse> AjoutDansProvincePaysValidationAsync(this Adresse adresseAModifier, ApplicationDBContext _context, string province, string pays)
        {
            var provinceNormalised = province.Trim().ToLowerInvariant();
            var provinceNew = await _context.Provinces
                .FirstOrDefaultAsync(p => EF.Functions.Collate(p.Name.ToLower(), "Latin1_General_CI_AI") == provinceNormalised);
            if (provinceNew == null)
            {
                //Si aucune province ayant son nom existe déjà, en créer une ayant le nom choisi par l'utilisateur
                provinceNew = new Province { Name = province.Trim() };
                _context.Provinces.Add(provinceNew);
            }

            var paysNormalised = pays.Trim().ToLowerInvariant();
            var paysNew = await _context.Pays
                .FirstOrDefaultAsync(p => EF.Functions.Collate(p.Name.ToLower(), "Latin1_General_CI_AI") == paysNormalised);

            if (paysNew == null)
            {
                paysNew = new Pays { Name = pays.Trim() };
                _context.Pays.Add(paysNew);
            }

            //Pour avoir l'id du pays/province si nous venons de le créer
            //await _context.SaveChangesAsync();

            adresseAModifier.Pays = paysNew;
            adresseAModifier.Province = provinceNew;

            return adresseAModifier;
        }
    }
}
