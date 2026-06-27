using Microsoft.EntityFrameworkCore;
using NuGet.ProjectModel;
using Projet.Data;
using Projet.Models.Carte;
using Projet.ViewModels;

namespace Projet.Services
{
    public class CardService
    {
        private readonly ApplicationDBContext _context;

        public CardService(ApplicationDBContext context)
        {
            _context = context;
        }
        public async Task<List<string>> GetSuggestionsAsync(string term)
        {
            if (string.IsNullOrWhiteSpace(term) || term.Length < 3)
                return new List<string>();

            var termTrimmed = term.Trim();
            var termLower = termTrimmed.ToLowerInvariant();
            var patternStart = termTrimmed + "%";
            var patternContains = "%" + termTrimmed + "%";
            return await _context.ForeignData
                .Include(fd => fd.Langue)
                .Where(fd =>
                    (fd.Langue != null &&
                    (fd.Langue.Nom == "English" || fd.Langue.Nom == "French")) &&
                    (EF.Functions.Like(EF.Functions.Collate(fd.NomCarte, "Latin1_General_CI_AI"), patternStart) ||
                    EF.Functions.Like(EF.Functions.Collate(fd.NomCarte, "Latin1_General_CI_AI"), patternContains)))
                .Select(fd => fd.NomCarte)
                .Distinct()
                .AsNoTracking()
                // Trier : d'abord celles qui commencent par le terme, puis celles qui contiennent le terme
                // Dans chaque groupe, trier alphabétiquement
                .OrderByDescending(n => EF.Functions.Like(EF.Functions.Collate(n, "Latin1_General_CI_AI"), patternStart)) // True (1) avant False (0)
                .ThenBy(n => n)
                .Take(5)
                .ToListAsync();
        }
        public ForeignData? ObtenirForeignDataParId(int foreignDataId)
        {
            return ObtenirRequeteForeignData()
                .FirstOrDefault(fd => fd.Id == foreignDataId);
        }

        public ForeignData? ObtenirForeignData(int carteJeuId, int? langueId, bool estFoil)
        {
            var query = ObtenirRequeteForeignData()
                .Where(fd => fd.CarteJeuId == carteJeuId &&
                            ((estFoil && fd.AFoil) || (!estFoil && fd.ANonFoil)));

            if (langueId.HasValue)
            {
                var foreignData = query.FirstOrDefault(fd => fd.LangueId == langueId.Value);
                if (foreignData != null)
                    return foreignData;
            }

            return query.FirstOrDefault();
        }

        public InventaireCarte? ObtenirInventaireCarte(int foreignDataId, bool estFoil)
        {
            return _context.InventaireCartes
                .AsNoTracking()
                .Include(ic => ic.Condition)
                .FirstOrDefault(ic => ic.ForeignDataId == foreignDataId && ic.EstFoil == estFoil);
        }

        public List<LangueDisponible> ObtenirLanguesDisponibles(int carteJeuId, string numeroCarte, bool foil)
        {
            var groupsFd = _context.ForeignData
                .AsNoTracking()
                .Where(fd => fd.CarteJeuId == carteJeuId && fd.Langue != null)
                .Select(fd => new
                {
                    LangueDisponible = new LangueDisponible
                    {
                        ForeignDataId = fd.Id,
                        Nom = fd.Langue!.Nom,
                        EstFoil = foil ? fd.AFoil : fd.ANonFoil
                    },
                    fd.NumeroCarte,
                }).GroupBy(fd => fd.LangueDisponible.Nom);
            var listeLanguesDisponible = new List<LangueDisponible>();
            foreach (var group in groupsFd)
            {
                LangueDisponible? bonneLangueDisponible = null;
                foreach (var fd in group)
                {
                    if (fd.NumeroCarte == numeroCarte)
                    {
                        bonneLangueDisponible = fd.LangueDisponible;
                        if (bonneLangueDisponible.EstFoil)
                        {
                            //Ce fd a le bon numéro et le bon foil, donc on ne cherche plus
                            break;
                        }
                    }
                }
                if (bonneLangueDisponible != null)
                {
                    //Une carte de ce groupe a le bon numéro mais pas le bon foil
                    listeLanguesDisponible.Add(bonneLangueDisponible!);
                }
                else
                {
                    //Si aucune foreignData n'avait le bon numéro dans cette langue, ajouter le premier fd qui a le bon foil
                    var ld = group.Where(fd => (fd.LangueDisponible.EstFoil)).Select(fd => fd.LangueDisponible).FirstOrDefault();
                    if (ld == null)
                    {
                        //Aucune carte de ce groupe a le bon foil ou le bon numero, donc ajouter la première langue disponible
                        ld = group.Select(fd => fd.LangueDisponible).First();
                        if (!ld.EstFoil)
                        {
                            //Si il n'a pas le foil souhaité, son foil est l'inverse de ce que foil veut
                            ld.EstFoil = !foil;
                        }
                    }
                    listeLanguesDisponible.Add(ld);
                }
            }
            return listeLanguesDisponible.OrderBy(l => l.Nom).ToList();
        }
        public List<NumeroDisponible> ObtenirNumerosDisponibles(int carteJeuId, int langueId, bool foil)
        {
            return _context.ForeignData
                .AsNoTracking()
                .Where(fd => fd.CarteJeuId == carteJeuId)
                .Where(fd => fd.LangueId == langueId)
                .Where(fd => (foil ? fd.AFoil : fd.ANonFoil))
                .Select(fd => new NumeroDisponible
                {
                    ForeignDataId = fd.Id,
                    NumeroCarte = fd.NumeroCarte
                }).ToList()
                .DistinctBy(fd => fd.NumeroCarte)
                .OrderBy(n => n.NumeroCarte)
                .ToList();
        }

        public List<ForeignData> ObtenirCartesSimilaires(ForeignData reference, int nombreMaxResultats = 4)
        {
            var memeSerie = ObtenirRequeteForeignData()
                .Where(fd => fd.Id != reference.Id &&
                            fd.CarteJeu.SerieId == reference.CarteJeu.SerieId &&
                            fd.LangueId == reference.LangueId)
                .ToList();

            var correspondancesExactes = FiltrerCorrespondancesExactes(memeSerie, reference);
            if (correspondancesExactes.Count >= nombreMaxResultats)
            {
                return TrierEtLimiterCartesSimilaires(correspondancesExactes, reference, nombreMaxResultats);
            }

            var memeSerieCouleur = FiltrerMemeCouleur(memeSerie, reference, correspondancesExactes);

            var combinaison = CombinerCartesSimilaires(correspondancesExactes, memeSerieCouleur, memeSerie, nombreMaxResultats);

            return TrierEtLimiterCartesSimilaires(combinaison, reference, nombreMaxResultats);
        }

        private IQueryable<ForeignData> ObtenirRequeteForeignData(bool avecSuivi = false)
        {
            var query = _context.ForeignData.AsQueryable();

            if (!avecSuivi)
                query = query.AsNoTracking();

            return query
                .Include(fd => fd.CarteJeu)
                    .ThenInclude(c => c.Serie)
                .Include(fd => fd.CarteJeu)
                    .ThenInclude(c => c.Artiste)
                .Include(fd => fd.CarteJeu)
                    .ThenInclude(c => c.Rarete)
                .Include(fd => fd.Langue);
        }

        private static List<ForeignData> FiltrerCorrespondancesExactes(List<ForeignData> cartes, ForeignData reference)
        {
            return cartes
                .Where(fd => fd.CarteJeu.TypeComplet == reference.CarteJeu.TypeComplet &&
                             fd.CarteJeu.Couleurs == reference.CarteJeu.Couleurs)
                .ToList();
        }

        private static List<ForeignData> FiltrerMemeCouleur(
            List<ForeignData> cartes,
            ForeignData reference,
            List<ForeignData> cartesAExclure)
        {
            return cartes
                .Where(fd => fd.CarteJeu.Couleurs == reference.CarteJeu.Couleurs &&
                             !cartesAExclure.Contains(fd))
                .ToList();
        }

        private static List<ForeignData> CombinerCartesSimilaires(
            List<ForeignData> correspondancesExactes,
            List<ForeignData> memeCouleur,
            List<ForeignData> toutesCartesSerie,
            int nombreMaxResultats)
        {
            var combinaison = correspondancesExactes.Concat(memeCouleur).Take(nombreMaxResultats).ToList();

            if (combinaison.Count < nombreMaxResultats)
            {
                var restantes = toutesCartesSerie
                    .Where(fd => !combinaison.Contains(fd))
                    .Take(nombreMaxResultats - combinaison.Count)
                    .ToList();

                combinaison.AddRange(restantes);
            }

            return combinaison;
        }

        private static List<ForeignData> TrierEtLimiterCartesSimilaires(
            List<ForeignData> cartes,
            ForeignData reference,
            int nombreMaxResultats)
        {
            return cartes
                .Take(nombreMaxResultats)
                .ToList();
        }
    }
}