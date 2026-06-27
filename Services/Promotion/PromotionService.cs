using Ganss.Xss;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models;
using Projet.ViewModels.Promotion;
using System.Text.Json;

namespace Projet.Services.Promotion
{
    public interface IPromotionService
    {
        List<int> GetIdsActivelyInPromotion();
        List<Models.Promotion> GetPromotionsActive();
        Task<PromotionIndexViewModel> GetIndexAsync(string? q, int page, int pageSize);
        Task<PromotionCreateViewModel> BuildCreateViewModelAsync(int page, int pageSize, int id = 0, string? mode = null);
        Task UpdateSessionSelectionsAsync(string currentPageForeignIdsString, int[]? selectedFoilIds, int[]? selectedNonFoilIds);
        Task<(bool Success, string? ErrorMessage)> SavePromotionAsync(PromotionCreateViewModel promotionVM);
        Task ApplyPageSelectionsToPromotionAsync(int editId, List<int> currentIds, int[]? selectedFoilIds, int[]? selectedNonFoilIds);
        Task DeletePromotionAsync(int id);
        void ClearPromotionSession();
    }

    public class PromotionService : IPromotionService
    {
        private readonly ApplicationDBContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly HtmlSanitizer _sanitizer;

        private const string SessionKeyFoil = "PromotionSelectedFoilIds";
        private const string SessionKeyNonFoil = "PromotionSelectedNonFoilIds";
        private const string SessionKeyPromotionIds = "PromotionIds";
        private const string SessionKeyPromotionData = "PromotionData";
        private const string SessionKeyPromotionEditId = "PromotionEditId";

        public PromotionService(ApplicationDBContext context, IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _sanitizer = new HtmlSanitizer();
            _sanitizer.AllowedAttributes.Add("class");
        }

        private ISession Session => _httpContextAccessor.HttpContext!.Session;
        public List<int> GetIdsActivelyInPromotion()
        {
            var aujourdhui = DateOnly.FromDateTime(DateTime.Now);
            return _context.Promotions
                .Where(p => p.DateDebut <= aujourdhui && p.DateFin >= aujourdhui)
                .SelectMany(p => p.PromotionForeignDatas.Select(pfd => pfd.ForeignDataId))
                .Distinct()
                .ToList();
        }
        public List<Models.Promotion> GetPromotionsActive()
        {
            var aujourdhui = DateOnly.FromDateTime(DateTime.Now);
            return _context.Promotions.Where(p => p.DateFin.CompareTo(aujourdhui) >= 0).Where(p => aujourdhui.CompareTo(p.DateFin) >= 0)
                .Include(p => p.PromotionForeignDatas).ThenInclude(pfd => pfd.ForeignData).ToList();
        }
        public async Task<PromotionIndexViewModel> GetIndexAsync(string? q, int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize <= 0 || pageSize > 100) pageSize = 20;

            var promotionsQueryable = _context.Promotions.AsQueryable();
            if (!string.IsNullOrWhiteSpace(q))
            {
                if (int.TryParse(q, out var number))
                {
                    promotionsQueryable = promotionsQueryable.Where(p => ((int)(p.Rabais * 100) == number));
                }
                else
                {
                    q = q.Trim().ToLower();
                    promotionsQueryable = promotionsQueryable.Where(p => p.Texte.ToLower().Contains(q));
                }
            }

            var total = await promotionsQueryable.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var promotions = await promotionsQueryable
                .OrderByDescending(p => p.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Include(p => p.PromotionForeignDatas)
                .ToListAsync();

            var items = promotions.Select(p => new PromotionItemIndexViewModel
            {
                Promotion = p,
                NmbCarte = p.PromotionForeignDatas?.Count() ?? 0
            }).ToList();

            return new PromotionIndexViewModel
            {
                Page = page,
                PageSize = pageSize,
                Total = total,
                Q = q,
                Promotions = items
            };
        }

        public async Task<PromotionCreateViewModel> BuildCreateViewModelAsync(int page, int pageSize, int id = 0, string? mode = null)
        {
            var stringIds = Session.GetString(SessionKeyPromotionIds);

            if (id != 0)
            {
                int? editId = Session.GetInt32(SessionKeyPromotionEditId);

                if (!string.IsNullOrEmpty(stringIds) && (editId == null || editId != id))
                {
                    ClearPromotionSession();
                    stringIds = "[]";
                }
            }

            if (string.IsNullOrEmpty(stringIds))
            {
                if (id == 0)
                {
                    return new PromotionCreateViewModel();
                }
                stringIds = "[]";
            }

            var ids = JsonSerializer.Deserialize<List<int>>(stringIds) ?? new List<int>();

            var viewModel = new PromotionCreateViewModel();
            var sessionPromotionData = Session.GetString(SessionKeyPromotionData);
            if (!string.IsNullOrEmpty(sessionPromotionData))
            {
                viewModel = JsonSerializer.Deserialize<PromotionCreateViewModel>(sessionPromotionData) ?? new PromotionCreateViewModel();
            }

            if (id != 0)
            {
                var promotionTemplate = await _context.Promotions
                    .Include(p => p.PromotionForeignDatas)
                    .FirstOrDefaultAsync(p => p.Id == id);

                if (promotionTemplate != null)
                {
                    if (viewModel.MaxParClient == default)
                        viewModel.MaxParClient = promotionTemplate.MaxParClient;
                    if (string.IsNullOrWhiteSpace(viewModel.Texte))
                        viewModel.Texte = promotionTemplate.Texte;
                    if (viewModel.Rabais == default)
                        viewModel.Rabais = promotionTemplate.Rabais * 100;

                    var oldIds = promotionTemplate.PromotionForeignDatas.Select(pfd => pfd.ForeignDataId);
                    var newIds = ids.Except(oldIds).ToList();
                    ids.AddRange(promotionTemplate.PromotionForeignDatas.Select(pfd => pfd.ForeignDataId));
                    Session.SetString(SessionKeyPromotionIds, JsonSerializer.Serialize(ids));

                    if (mode == "edit")
                    {
                        if (newIds.Any())
                        {
                            await EnsureDefaultSelectionsInitializedAsync(ids);
                            await UpdatePromotionFromTemplateAsync(promotionTemplate);
                        }

                        if (viewModel.DateDebut == default)
                            viewModel.DateDebut = promotionTemplate.DateDebut;
                        if (viewModel.DateFin == default)
                            viewModel.DateFin = promotionTemplate.DateFin;

                        Session.SetInt32(SessionKeyPromotionEditId, id);
                    }
                }
            }

            if (!ids.Any())
                return viewModel;

            await EnsureDefaultSelectionsInitializedAsync(ids);

            // Pagination
            if (page < 1) page = 1;
            if (pageSize <= 0 || pageSize > 100) pageSize = 20;

            var queryPrePagination = _context.ForeignData.Where(fd => ids.Contains(fd.Id)).OrderBy(fd => fd.CarteJeuId);
            viewModel.Total = await queryPrePagination.CountAsync();
            int nmbPage = (int)Math.Ceiling((double)viewModel.Total / pageSize);
            if (page > nmbPage) page = nmbPage;
            viewModel.Page = page;
            viewModel.PageSize = pageSize;

            var persistedFoil = JsonSerializer.Deserialize<List<int>>(Session.GetString(SessionKeyFoil) ?? "[]")!;
            var persistedNonFoil = JsonSerializer.Deserialize<List<int>>(Session.GetString(SessionKeyNonFoil) ?? "[]")!;

            var query = queryPrePagination
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .GroupBy(fd => fd.CarteJeuId);

            var cartes = (await query.ToDictionaryAsync(g => g.Key, g => g.ToList()))
                    .Values.Select(innerList => innerList
                        .Select(fd => (foreignData: fd, FoilSelection: persistedFoil.Contains(fd.Id), NonFoilSelection: persistedNonFoil.Contains(fd.Id)))
                        .ToList())
                .ToList();

            viewModel.CartesPromo = cartes;
            return viewModel;
        }

        public Task UpdateSessionSelectionsAsync(string CurrentPageForeignIdsString, int[]? selectedFoilIds, int[]? selectedNonFoilIds)
        {
            var currentIds = (string.IsNullOrWhiteSpace(CurrentPageForeignIdsString))
                ? new List<int>()
                : CurrentPageForeignIdsString.Split(',').Select(s => int.Parse(s)).ToList();

            var persistedFoil = JsonSerializer.Deserialize<List<int>>(Session.GetString(SessionKeyFoil) ?? "[]")!;
            var persistedNonFoil = JsonSerializer.Deserialize<List<int>>(Session.GetString(SessionKeyNonFoil) ?? "[]")!;

            persistedFoil = persistedFoil.Except(currentIds).ToList();
            persistedNonFoil = persistedNonFoil.Except(currentIds).ToList();

            if (selectedFoilIds != null && selectedFoilIds.Length > 0)
            {
                foreach (var id in selectedFoilIds.Except(persistedFoil))
                    persistedFoil.Add(id);
            }

            if (selectedNonFoilIds != null && selectedNonFoilIds.Length > 0)
            {
                foreach (var id in selectedNonFoilIds.Except(persistedNonFoil))
                    persistedNonFoil.Add(id);
            }

            Session.SetString(SessionKeyFoil, JsonSerializer.Serialize(persistedFoil));
            Session.SetString(SessionKeyNonFoil, JsonSerializer.Serialize(persistedNonFoil));
            return Task.CompletedTask;
        }

        public async Task<(bool Success, string? ErrorMessage)> SavePromotionAsync(PromotionCreateViewModel promotionVM)
        {
            var persistedFoil = JsonSerializer.Deserialize<List<int>>(Session.GetString(SessionKeyFoil) ?? "[]")!;
            var persistedNonFoil = JsonSerializer.Deserialize<List<int>>(Session.GetString(SessionKeyNonFoil) ?? "[]")!;
            HashSet<int> totalIds = new HashSet<int>();
            totalIds.UnionWith(persistedFoil);
            totalIds.UnionWith(persistedNonFoil);

            var promotionForeignDatas = totalIds.Select(id => new ForeignDataPromotion
            {
                ForeignDataId = id,
                InclutFoil = persistedFoil.Contains(id),
                InclutNonFoil = persistedNonFoil.Contains(id)
            }).ToList();

            if (!promotionForeignDatas.Any())
            {
                return (false, "Vous devez inclure des cartes dans la promotion.");
            }

            var promotion = new Models.Promotion
            {
                Texte = _sanitizer.Sanitize(promotionVM.Texte), // Salut Charles, ici je sanitize avant de le mettre dans la base de donnée 😊
                DateDebut = promotionVM.DateDebut,
                DateFin = promotionVM.DateFin,
                Rabais = promotionVM.Rabais / 100.0,
                MaxParClient = promotionVM.MaxParClient,
                PromotionForeignDatas = promotionForeignDatas
            };

            var id = Session.GetInt32(SessionKeyPromotionEditId) ?? 0;
            if (id != 0)
            {
                promotion.Id = id;
                await UpdatePromotionFromDtoAsync(promotion);
            }
            else
            {
                _context.Add(promotion);
                await _context.SaveChangesAsync();
                ClearPromotionSession();
            }

            return (true, null);
        }

        public async Task ApplyPageSelectionsToPromotionAsync(int editId, List<int> currentIds, int[]? selectedFoilIds, int[]? selectedNonFoilIds)
        {
            // Update in-session first
            await UpdateSessionSelectionsAsync(string.Join(",", currentIds), selectedFoilIds, selectedNonFoilIds);

            // If editing persisted promotion, apply page changes to DB
            var promotionToUpdate = await _context.Promotions
                .Include(p => p.PromotionForeignDatas)
                .FirstOrDefaultAsync(p => p.Id == editId);

            if (promotionToUpdate == null) return;

            foreach (var fid in currentIds)
            {
                bool foilSelected = selectedFoilIds != null && selectedFoilIds.Contains(fid);
                bool nonfoilSelected = selectedNonFoilIds != null && selectedNonFoilIds.Contains(fid);

                var existing = promotionToUpdate.PromotionForeignDatas.FirstOrDefault(x => x.ForeignDataId == fid);

                if (foilSelected || nonfoilSelected)
                {
                    if (existing == null)
                    {
                        var newRel = new ForeignDataPromotion
                        {
                            PromotionId = editId,
                            ForeignDataId = fid,
                            InclutFoil = foilSelected,
                            InclutNonFoil = nonfoilSelected
                        };
                        _context.ForeignDataPromotion.Add(newRel);
                    }
                    else
                    {
                        existing.InclutFoil = foilSelected;
                        existing.InclutNonFoil = nonfoilSelected;
                        _context.ForeignDataPromotion.Update(existing);
                    }
                }
                else
                {
                    if (existing != null)
                    {
                        _context.ForeignDataPromotion.Remove(existing);
                    }
                }
            }

            await _context.SaveChangesAsync();

            var refreshed = await _context.Promotions
                .Where(p => p.Id == editId)
                .SelectMany(p => p.PromotionForeignDatas)
                .ToListAsync();

            var persistedFoil = refreshed.Where(r => r.InclutFoil).Select(r => r.ForeignDataId).Distinct().ToList();
            var persistedNonFoil = refreshed.Where(r => r.InclutNonFoil).Select(r => r.ForeignDataId).Distinct().ToList();

            Session.SetString(SessionKeyFoil, JsonSerializer.Serialize(persistedFoil));
            Session.SetString(SessionKeyNonFoil, JsonSerializer.Serialize(persistedNonFoil));

            var allIds = refreshed.Select(r => r.ForeignDataId).Distinct().ToList();
            Session.SetString(SessionKeyPromotionIds, JsonSerializer.Serialize(allIds));
        }

        public async Task DeletePromotionAsync(int id)
        {
            var promotion = await _context.Promotions.Include(p => p.PromotionForeignDatas).FirstOrDefaultAsync(p => p.Id == id);
            if (promotion == null) return;

            _context.ForeignDataPromotion.RemoveRange(promotion.PromotionForeignDatas);
            _context.Promotions.Remove(promotion);
            await _context.SaveChangesAsync();
            ClearPromotionSession();
        }

        public void ClearPromotionSession()
        {
            Session.Remove(SessionKeyFoil);
            Session.Remove(SessionKeyNonFoil);
            Session.Remove(SessionKeyPromotionData);
            Session.Remove(SessionKeyPromotionIds);
            Session.Remove(SessionKeyPromotionEditId);
        }

        private async Task EnsureDefaultSelectionsInitializedAsync(List<int> promotionForeignIds)
        {
            var persistedFoil = JsonSerializer.Deserialize<List<int>>(Session.GetString(SessionKeyFoil) ?? "[]")!;
            var persistedNonFoil = JsonSerializer.Deserialize<List<int>>(Session.GetString(SessionKeyNonFoil) ?? "[]")!;

            if (promotionForeignIds == null || promotionForeignIds.Count == 0) return;

            var editId = Session.GetInt32(SessionKeyPromotionEditId) ?? 0;
            if (editId != 0)
            {
                var ids = await _context.ForeignDataPromotion
                    .Where(fdp => fdp.PromotionId == editId)
                    .Select(fdp => new { fdp.ForeignDataId, fdp.InclutFoil, fdp.InclutNonFoil })
                    .ToListAsync();

                var idsFoil = ids.Where(r => r.InclutFoil).Select(r => r.ForeignDataId).Distinct().ToList();
                var idsNonFoil = ids.Where(r => r.InclutNonFoil).Select(r => r.ForeignDataId).Distinct().ToList();

                var newIds = promotionForeignIds.Except(ids.Select(fd => fd.ForeignDataId)).ToList();
                if (newIds.Any())
                {
                    var newIdsFoil = await _context.ForeignData
                        .Where(fd => fd.AFoil && newIds.Contains(fd.Id))
                        .Select(fd => fd.Id)
                        .ToListAsync();
                    var newIdsNonFoil = await _context.ForeignData
                        .Where(fd => fd.ANonFoil && newIds.Contains(fd.Id))
                        .Select(fd => fd.Id)
                        .ToListAsync();

                    if (newIdsFoil != null) idsFoil.AddRange(newIdsFoil);
                    if (newIdsNonFoil != null) idsNonFoil.AddRange(newIdsNonFoil);
                }

                Session.SetString(SessionKeyFoil, JsonSerializer.Serialize(idsFoil));
                Session.SetString(SessionKeyNonFoil, JsonSerializer.Serialize(idsNonFoil));
                return;
            }

            var fds = await _context.ForeignData
                .Where(fd => promotionForeignIds.Contains(fd.Id))
                .Select(fd => new { fd.Id, fd.AFoil, fd.ANonFoil })
                .ToListAsync();

            var idsNotInPersistedFoil = fds.Where(x => x.AFoil && !persistedFoil.Contains(x.Id)).Select(x => x.Id);
            persistedFoil.AddRange(idsNotInPersistedFoil);

            var idsNotInPersistedNonFoil = fds.Where(x => x.ANonFoil && !persistedNonFoil.Contains(x.Id)).Select(x => x.Id);
            persistedNonFoil.AddRange(idsNotInPersistedNonFoil);

            Session.SetString(SessionKeyFoil, JsonSerializer.Serialize(persistedFoil.Distinct().ToList()));
            Session.SetString(SessionKeyNonFoil, JsonSerializer.Serialize(persistedNonFoil.Distinct().ToList()));
        }

        private async Task UpdatePromotionFromTemplateAsync(Models.Promotion promotionTemplate)
        {
            var ids = JsonSerializer.Deserialize<List<int>>(Session.GetString(SessionKeyPromotionIds) ?? "[]")!;
            ids.AddRange(promotionTemplate.PromotionForeignDatas.Select(pfd => pfd.ForeignDataId));
            Session.SetString(SessionKeyPromotionIds, JsonSerializer.Serialize(ids));

            await EnsureDefaultSelectionsInitializedAsync(ids);
        }

        private async Task UpdatePromotionFromDtoAsync(Models.Promotion promotionNew)
        {
            var promotion = await _context.Promotions.Include(p => p.PromotionForeignDatas).FirstAsync(p => p.Id == promotionNew.Id);
            var idFoils = JsonSerializer.Deserialize<List<int>>(Session.GetString(SessionKeyFoil) ?? "[]")!;
            var idNonFoils = JsonSerializer.Deserialize<List<int>>(Session.GetString(SessionKeyNonFoil) ?? "[]")!;
            var ids = JsonSerializer.Deserialize<List<int>>(Session.GetString(SessionKeyPromotionIds) ?? "[]")!;

            promotion.Texte = promotionNew.Texte;
            promotion.DateDebut = promotionNew.DateDebut;
            promotion.DateFin = promotionNew.DateFin;
            promotion.Rabais = promotionNew.Rabais;
            promotion.MaxParClient = promotionNew.MaxParClient;

            promotion.PromotionForeignDatas.Clear();
            promotion.PromotionForeignDatas = ids
                .Select(id => new ForeignDataPromotion
                {
                    PromotionId = promotionNew.Id,
                    ForeignDataId = id,
                    InclutFoil = idFoils.Contains(id),
                    InclutNonFoil = idNonFoils.Contains(id)
                })
                .ToList();

            await _context.SaveChangesAsync();
            ClearPromotionSession();
        }
    }
}
