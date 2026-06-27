using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models.Carte;

namespace Projet.Services.Inventaire
{
    public interface IInventaireUpdateService
    {
        Task<(bool Success, string Message, int ModificationsBloquees, int Creations, int ModificationsAppliquees)> SaveInventaireAsync(
            List<InventaireItemUpdateDto> updates,
            bool isGerant = false);

        Task<(bool Success, string Message)> UpdateEstFoilAsync(Dictionary<int, bool> inventaireCarteIdToEstFoil);

        Task ReduceInventoryAsync(int inventaireCarteId, int qte);

        Task AddToInventoryAsync(int inventaireCarteId, int qte);
    }

    public class InventaireUpdateService : IInventaireUpdateService
    {
        private readonly ApplicationDBContext _context;

        public InventaireUpdateService(ApplicationDBContext context)
        {
            _context = context;
        }

        public async Task<(bool Success, string Message, int ModificationsBloquees, int Creations, int ModificationsAppliquees)> SaveInventaireAsync(
            List<InventaireItemUpdateDto> updates,
            bool isGerant = false)
        {
            if (updates == null || updates.Count == 0)
                return (true, "Aucune modification à effectuer.", 0, 0, 0);

            var inventaire = await GetInventairePrincipalAsync();
            if (inventaire == null)
                return (false, "Aucun inventaire trouvée.", 0, 0, 0);

            var updatesValides = updates.Where(u => u.ForeignDataId.HasValue).ToList();
            if (!updatesValides.Any())
                return (true, "Aucune modification à effectuer.", 0, 0, 0);

            var foreignDatas = await LoadForeignDatasAsync(updatesValides);
            var conditionsValides = await LoadConditionsValidesAsync(updatesValides);

            int modificationsAppliquees = 0;
            int modificationsBloquees = 0;
            int creations = 0;
            int erreurs = 0;

            foreach (var update in updatesValides)
            {
                var result = await ProcessUpdateAsync(update, inventaire.Id, foreignDatas, conditionsValides);

                switch (result)
                {
                    case UpdateResult.Modified:
                        modificationsAppliquees++;
                        break;
                    case UpdateResult.Created:
                        creations++;
                        break;
                    case UpdateResult.Error:
                        erreurs++;
                        break;
                }
            }

            if (erreurs > 0)
                return (false, $"Erreur: {erreurs} modification(s) n'ont pas pu être appliquée(s).", modificationsBloquees, creations, modificationsAppliquees);

            if (modificationsAppliquees > 0 || creations > 0)
                await _context.SaveChangesAsync();

            var message = BuildResultMessage(modificationsBloquees, modificationsAppliquees, creations);
            return (true, message, modificationsBloquees, creations, modificationsAppliquees);
        }

        public async Task<(bool Success, string Message)> UpdateEstFoilAsync(Dictionary<int, bool> inventaireCarteIdToEstFoil)
        {
            if (inventaireCarteIdToEstFoil.Count == 0)
                return (true, "Aucune modification de finition à effectuer.");

            var ids = inventaireCarteIdToEstFoil.Keys.ToList();
            var lignes = await _context.InventaireCartes
                .Include(ic => ic.ForeignData)
                .Where(ic => ids.Contains(ic.Id))
                .ToListAsync();

            int modificationsAppliquees = 0;
            int erreurs = 0;

            foreach (var ligne in lignes)
            {
                if (!inventaireCarteIdToEstFoil.TryGetValue(ligne.Id, out var nouvelleEstFoil))
                    continue;

                if (ligne.EstFoil == nouvelleEstFoil)
                    continue;

                if (!CanChangeFinition(ligne, nouvelleEstFoil))
                {
                    erreurs++;
                    continue;
                }

                ligne.EstFoil = nouvelleEstFoil;
                modificationsAppliquees++;
            }

            if (modificationsAppliquees > 0)
                await _context.SaveChangesAsync();

            if (erreurs > 0)
                return (false, $"Erreur: {erreurs} modifications de finition n'ont pas pu être appliquées.");

            if (modificationsAppliquees == 0)
                return (true, "Aucune modification de finition nécessaire.");

            return (true, $"{modificationsAppliquees} modification(s) de finition appliquée(s) avec succès.");
        }

        public async Task ReduceInventoryAsync(int inventaireCarteId, int qte)
        {
            var carte = await _context.InventaireCartes.FindAsync(inventaireCarteId);
            if (carte != null)
            {
                carte.Quantite = Math.Max(0, carte.Quantite - qte);
                await _context.SaveChangesAsync();
            }
        }

        public async Task AddToInventoryAsync(int inventaireCarteId, int qte)
        {
            var carte = await _context.InventaireCartes
                .Where(ic => ic.Id == inventaireCarteId)
                .FirstOrDefaultAsync();

            if (carte != null)
            {
                carte.Quantite += qte;
                await _context.SaveChangesAsync();
            }
        }

        #region Private Helper Methods

        private enum UpdateResult
        {
            NoChange,
            Modified,
            Created,
            Error
        }

        private async Task<Models.Inventaire?> GetInventairePrincipalAsync()
        {
            return await _context.Inventaires
                .OrderBy(i => i.Id)
                .FirstOrDefaultAsync();
        }

        private async Task<Dictionary<int, ForeignData>> LoadForeignDatasAsync(List<InventaireItemUpdateDto> updates)
        {
            var foreignDataIds = updates.Select(u => u.ForeignDataId!.Value).Distinct().ToList();
            return await _context.ForeignData
                .Where(fd => foreignDataIds.Contains(fd.Id))
                .ToDictionaryAsync(fd => fd.Id);
        }

        private async Task<HashSet<int>> LoadConditionsValidesAsync(List<InventaireItemUpdateDto> updates)
        {
            var conditionIds = updates.Select(u => u.ConditionId).Distinct().ToList();
            var conditionsValidesList = await _context.Conditions
                .Where(c => conditionIds.Contains(c.Id))
                .Select(c => c.Id)
                .ToListAsync();
            return conditionsValidesList.ToHashSet();
        }

        private async Task<UpdateResult> ProcessUpdateAsync(
            InventaireItemUpdateDto update,
            int inventaireId,
            Dictionary<int, ForeignData> foreignDatas,
            HashSet<int> conditionsValides)
        {
            if (!foreignDatas.TryGetValue(update.ForeignDataId!.Value, out var foreignData))
                return UpdateResult.Error;

            if (update.ConditionId <= 0 || !conditionsValides.Contains(update.ConditionId))
                return UpdateResult.Error;
            if (!AdjustEstFoil(update, foreignData))
                return UpdateResult.Error;

            // Mettre à jour le MaxClient sur la ForeignData (foil ou non-foil)
            var desiredMax = update.MaxClient > 0 ? update.MaxClient : 4;
            bool maxChanged = false;
            if (update.EstFoil)
            {
                if (foreignData.MaxClientFoil != desiredMax)
                {
                    foreignData.MaxClientFoil = desiredMax;
                    maxChanged = true;
                }
            }
            else
            {
                if (foreignData.MaxClientNonFoil != desiredMax)
                {
                    foreignData.MaxClientNonFoil = desiredMax;
                    maxChanged = true;
                }
            }

            var inventaireCarteExistante = await FindExistingInventaireCarteAsync(
                inventaireId,
                update.ForeignDataId.Value,
                update.ConditionId,
                update.EstFoil);

            if (inventaireCarteExistante != null)
            {
                var result = UpdateExistingCarte(inventaireCarteExistante, update.Quantite);
                // Si MaxClient a changé OU la quantité a changé, considérer comme modifié
                if (maxChanged || result == UpdateResult.Modified)
                    return UpdateResult.Modified;
                return result;
            }

            if (update.Quantite > 0 || update.ForeignDataId.HasValue)
            {
                CreateNewInventaireCarte(inventaireId, update);
                // Si on crée une nouvelle carte, compter comme création même si MaxClient a changé
                return UpdateResult.Created;
            }

            // Si pas d'InventaireCarte existante ou créée, mais MaxClient a changé, c'est une modification
            return maxChanged ? UpdateResult.Modified : UpdateResult.NoChange;
        }

        private static bool AdjustEstFoil(InventaireItemUpdateDto update, ForeignData foreignData)
        {
            if (update.EstFoil && !foreignData.AFoil)
            {
                if (foreignData.ANonFoil)
                {
                    update.EstFoil = false;
                }
                else
                {
                    return false;
                }
            }

            if (!update.EstFoil && !foreignData.ANonFoil)
            {
                if (foreignData.AFoil)
                {
                    update.EstFoil = true;
                }
                else
                {
                    return false;
                }
            }

            return true;
        }

        private async Task<InventaireCarte?> FindExistingInventaireCarteAsync(
            int inventaireId,
            int foreignDataId,
            int conditionId,
            bool estFoil)
        {
            return await _context.InventaireCartes
                .FirstOrDefaultAsync(ic => ic.InventaireId == inventaireId
                    && ic.ForeignDataId == foreignDataId
                    && ic.ConditionId == conditionId
                    && ic.EstFoil == estFoil);
        }

        private static UpdateResult UpdateExistingCarte(InventaireCarte carte, int newQuantite)
        {
            if (carte.Quantite == newQuantite)
                return UpdateResult.NoChange;

            carte.Quantite = newQuantite;
            return UpdateResult.Modified;
        }

        private void CreateNewInventaireCarte(int inventaireId, InventaireItemUpdateDto update)
        {
            var nouvelleInventaireCarte = new InventaireCarte
            {
                InventaireId = inventaireId,
                ForeignDataId = update.ForeignDataId!.Value,
                ConditionId = update.ConditionId,
                EstFoil = update.EstFoil,
                Quantite = update.Quantite
            };

            _context.InventaireCartes.Add(nouvelleInventaireCarte);
        }

        private static bool CanChangeFinition(InventaireCarte ligne, bool nouvelleEstFoil)
        {
            if (nouvelleEstFoil && ligne.ForeignData?.AFoil != true)
                return false;

            if (!nouvelleEstFoil && ligne.ForeignData?.ANonFoil != true)
                return false;

            return true;
        }

        private static string BuildResultMessage(int modificationsBloquees, int modificationsAppliquees, int creations)
        {
            if (modificationsBloquees > 0)
                return $"{modificationsBloquees} modification(s) bloquée(s) (quantité ne peut pas diminuer).";

            if (modificationsAppliquees > 0 || creations > 0)
                return "Modification enregistrée avec succès.";

            return "Aucune modification à effectuer.";
        }

        #endregion
    }
}

