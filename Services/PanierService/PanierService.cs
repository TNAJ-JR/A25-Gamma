using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Extensions;
using Projet.Models;

namespace Projet.Services.PanierService
{
    public class PanierService : IPanierService
    {
        private const string SessionKeyCart = "PANIER_ANONYME";
        private readonly IHttpContextAccessor _http;
        private readonly UserManager<ApplicationUser> _users;
        private readonly ApplicationDBContext _db;

        public PanierService(IHttpContextAccessor http, UserManager<ApplicationUser> users, ApplicationDBContext db)
        {
            _http = http;
            _users = users;
            _db = db;
        }

        private bool IsAuthenticated =>
            _http.HttpContext?.User?.Identity?.IsAuthenticated ?? false;

        private async Task<ApplicationUser?> TryGetUserAsync() =>
            await _users.GetUserAsync(_http.HttpContext!.User);


        private Panier GetSessionCart()
        {
            var s = _http.HttpContext!.Session;
            var p = s.GetObject<Panier>(SessionKeyCart);
            if (p == null) { p = new Panier(); s.SetObject(SessionKeyCart, p); }
            return p;
        }

        private void SaveSessionCart(Panier p)
        {
            _http.HttpContext!.Session.SetObject(SessionKeyCart, p);
        }


        private async Task<Panier> GetOrCreateDbCartAsync(ApplicationUser user, bool include = true)
        {
            IQueryable<Panier> q = _db.Paniers;
            if (include) q = q.Include(x => x.Lignes);

            var p = await q.FirstOrDefaultAsync(x => x.UserId == user.Id);
            if (p == null)
            {
                p = new Panier { UserId = user.Id };
                _db.Paniers.Add(p);
                await _db.SaveChangesAsync();
                if (include) p = await _db.Paniers.Include(x => x.Lignes).FirstAsync(x => x.Id == p.Id);
            }
            return p;
        }

        private static string BuildLigneId(string? userId, int foreignDataId, string numeroCarte, bool estFoil, int conditionId)
            => $"{userId ?? "anon"}|{foreignDataId}|{numeroCarte}|{(estFoil ? 1 : 0)}|{conditionId}";

        public async Task<Panier> GetAsync()
        {
            if (!IsAuthenticated)
            {
                return GetSessionCart();
            }
            var user = await TryGetUserAsync() ?? throw new InvalidOperationException("Utilisateur non reconnu.");
            return await GetOrCreateDbCartAsync(user, include: true);
        }

        public async Task<int> GetNbLignesAsync()
        {
            if (!IsAuthenticated)
            {
                return GetSessionCart().Lignes.Count;
            }

            var user = await TryGetUserAsync() ?? throw new InvalidOperationException("Utilisateur non reconnu.");
            var p = await GetOrCreateDbCartAsync(user, include: true);
            return p.Lignes.Count;
        }

        public async Task<Panier> AddOrUpdateByInventaireIdAsync(int inventaireCarteId, int quantite)
        {
            if (quantite < 1) quantite = 1;

            var inv = await _db.InventaireCartes
                .Include(i => i.ForeignData)
                .FirstOrDefaultAsync(i => i.Id == inventaireCarteId);

            if (inv == null || inv.Quantite - quantite < 0)
                throw new InvalidOperationException("Cet article n'est pas disponible en inventaire dans cette quantité.");

            var fd = inv.ForeignData ?? throw new InvalidOperationException("Données de Carte introuvables.");
            var aujourdhui = DateOnly.FromDateTime(DateTime.Today);
            var query = _db.ForeignDataPromotion
                .Include(fdp => fdp.Promotion)
                .Where(fdp => fdp.ForeignDataId == fd.Id)
                .Where(fdp => fdp.Promotion!.DateDebut <= aujourdhui && fdp.Promotion.DateFin >= aujourdhui)
                .Where(fdp => fdp.Promotion!.MaxParClient >= quantite);
            double prix;
            if (inv.EstFoil)
            {
                query = query.Where(fdp => fdp.InclutFoil);
                prix = fd.PrixFoil ?? 0.0;
            }
            else
            {
                query = query.Where(fdp => fdp.InclutNonFoil);
                prix = fd.PrixNonFoil ?? 0.0;
            }

            var rabais = await query.OrderByDescending(fdp => fdp.Promotion!.Rabais)
                .Select(fdp => fdp.Promotion!.Rabais)
                .FirstOrDefaultAsync();
            prix = prix * (1 - rabais);
            //double prix = inv.EstFoil
            //    ? fd.PrixFoil ?? 0.0
            //    : fd.PrixNonFoil ?? 0.0;

            var stockMax = Math.Min((inv.EstFoil) ? fd.MaxClientFoil : fd.MaxClientNonFoil, Math.Max(0, inv.Quantite));
            if (stockMax <= 0) throw new InvalidOperationException("Stock insuffisant.");

            if (!IsAuthenticated)
            {
                var p = GetSessionCart();
                var lid = BuildLigneId(null, inv.ForeignDataId, fd.NumeroCarte.ToString(), inv.EstFoil, inv.ConditionId);
                var ligne = p.Lignes.FirstOrDefault(x => x.LigneId == lid);

                if (ligne == null)
                {
                    p.Lignes.Add(new PanierLigne
                    {
                        LigneId = lid,
                        InventaireCarteId = inventaireCarteId,
                        ForeignDataId = inv.ForeignDataId,
                        NumeroCarte = fd.NumeroCarte.ToString(),
                        EstFoil = inv.EstFoil,
                        ConditionId = inv.ConditionId,
                        NomCarte = fd.NomCarte,
                        UrlImage = fd.UrlImage,
                        PrixUnitaire = (double)prix,
                        Quantite = Math.Min(quantite, stockMax)
                    });
                }
                else
                {
                    ligne.Quantite = Math.Min(stockMax, ligne.Quantite + quantite);
                    if (ligne.Quantite < 1) ligne.Quantite = 1;
                }

                SaveSessionCart(p);
                return p;
            }
            else
            {
                var user = await TryGetUserAsync() ?? throw new InvalidOperationException("Utilisateur non reconnu.");
                var p = await GetOrCreateDbCartAsync(user, include: true);

                var lid = BuildLigneId(user.Id, inv.ForeignDataId, fd.NumeroCarte.ToString(), inv.EstFoil, inv.ConditionId);
                var ligne = p.Lignes.FirstOrDefault(x => x.LigneId == lid);

                if (ligne == null)
                {
                    p.Lignes.Add(new PanierLigne
                    {
                        LigneId = lid,
                        PanierId = p.Id,
                        ForeignDataId = inv.ForeignDataId,
                        InventaireCarteId = inventaireCarteId,
                        NumeroCarte = fd.NumeroCarte.ToString(),
                        EstFoil = inv.EstFoil,
                        ConditionId = inv.ConditionId,
                        NomCarte = fd.NomCarte,
                        UrlImage = fd.UrlImage,
                        PrixUnitaire = (double)prix,
                        Quantite = Math.Min(quantite, stockMax)
                    });
                }
                else
                {
                    ligne.Quantite = Math.Min(stockMax, ligne.Quantite + quantite);
                    if (ligne.Quantite < 1) ligne.Quantite = 1;
                }

                await _db.SaveChangesAsync();
                return await _db.Paniers.Include(x => x.Lignes).FirstAsync(x => x.Id == p.Id);
            }
        }

        public async Task<Panier> SetQuantiteAsync(string ligneId, int quantite)
        {
            if (quantite < 1) quantite = 1;

            if (!IsAuthenticated)
            {
                var p = GetSessionCart();
                var l = p.Lignes.FirstOrDefault(x => x.LigneId == ligneId);
                if (l == null) return p;

                var invStock = await _db.InventaireCartes
                    .Where(i => i.ForeignDataId == l.ForeignDataId &&
                                i.EstFoil == l.EstFoil &&
                                i.ConditionId == l.ConditionId)
                    .SumAsync(i => (int?)i.Quantite) ?? 0;

                var stockMax = Math.Min(4, Math.Max(0, invStock));
                if (stockMax == 0)
                    p.Lignes.Remove(l);
                else
                    l.Quantite = Math.Min(quantite, stockMax);

                SaveSessionCart(p);
                return p;
            }
            else
            {
                var user = await TryGetUserAsync() ?? throw new InvalidOperationException("Utilisateur non reconnu.");
                var l = await _db.PanierLignes.Include(x => x.Panier)
                    .FirstOrDefaultAsync(x => x.LigneId == ligneId && x.Panier!.UserId == user.Id);
                if (l == null) return await GetAsync();

                var invStock = await _db.InventaireCartes
                    .Where(i => i.ForeignDataId == l.ForeignDataId &&
                                i.EstFoil == l.EstFoil &&
                                i.ConditionId == l.ConditionId)
                    .SumAsync(i => (int?)i.Quantite) ?? 0;

                var stockMax = Math.Min(4, Math.Max(0, invStock));
                if (stockMax == 0)
                    _db.PanierLignes.Remove(l);
                else
                    l.Quantite = Math.Min(quantite, stockMax);

                await _db.SaveChangesAsync();
                return await _db.Paniers.Include(x => x.Lignes).FirstAsync(x => x.Id == l.PanierId);
            }
        }

        public async Task<Panier> RemoveAsync(string ligneId)
        {
            if (!IsAuthenticated)
            {
                var p = GetSessionCart();
                p.Lignes.RemoveAll(x => x.LigneId == ligneId);
                SaveSessionCart(p);
                return p;
            }
            else
            {
                var user = await TryGetUserAsync() ?? throw new InvalidOperationException("Utilisateur non reconnu.");
                var l = await _db.PanierLignes.Include(x => x.Panier)
                    .FirstOrDefaultAsync(x => x.LigneId == ligneId && x.Panier!.UserId == user.Id);
                if (l != null)
                {
                    _db.PanierLignes.Remove(l);
                    await _db.SaveChangesAsync();
                }
                return await GetAsync();
            }
        }

        public async Task<Panier> ViderAsync()
        {
            if (!IsAuthenticated)
            {
                var p = new Panier();
                SaveSessionCart(p);
                return p;
            }
            else
            {
                var user = await TryGetUserAsync() ?? throw new InvalidOperationException("Utilisateur non reconnu.");
                var p = await _db.Paniers.Include(x => x.Lignes).FirstOrDefaultAsync(x => x.UserId == user.Id);
                if (p != null && p.Lignes.Count > 0)
                {
                    _db.PanierLignes.RemoveRange(p.Lignes);
                    await _db.SaveChangesAsync();
                }
                return await GetAsync();
            }
        }

        public async Task MergeAnonymousIntoUserAsync()
        {
            if (!IsAuthenticated) return;
            var user = await TryGetUserAsync();
            if (user == null) return;

            var anon = GetSessionCart();
            if (anon.Lignes.Count == 0) return;

            var p = await GetOrCreateDbCartAsync(user, include: true);

            foreach (var l in anon.Lignes)
            {
                // recalcul stock courant
                var invStock = await _db.InventaireCartes
                    .Where(i => i.ForeignDataId == l.ForeignDataId &&
                                i.EstFoil == l.EstFoil &&
                                i.ConditionId == l.ConditionId)
                    .SumAsync(i => (int?)i.Quantite) ?? 0;
                var stockMax = Math.Min(4, Math.Max(0, invStock));
                if (stockMax == 0) continue;

                var lid = BuildLigneId(user.Id, l.ForeignDataId, l.NumeroCarte, l.EstFoil, l.ConditionId);
                var exist = p.Lignes.FirstOrDefault(x => x.LigneId == lid);
                if (exist == null)
                {
                    p.Lignes.Add(new PanierLigne
                    {
                        LigneId = lid,
                        PanierId = p.Id,
                        ForeignDataId = l.ForeignDataId,
                        NumeroCarte = l.NumeroCarte,
                        EstFoil = l.EstFoil,
                        ConditionId = l.ConditionId,
                        NomCarte = l.NomCarte,
                        UrlImage = l.UrlImage,
                        PrixUnitaire = l.PrixUnitaire,
                        Quantite = Math.Min(l.Quantite, stockMax)
                    });
                }
                else
                {
                    exist.Quantite = Math.Min(stockMax, exist.Quantite + l.Quantite);
                }
            }

            await _db.SaveChangesAsync();

            // vider la session
            SaveSessionCart(new Panier());
        }

        public async Task<List<int>> GetInventaireIdsFromPanierAsync(Panier panier)
        {
            if (panier == null || panier.Lignes.Count == 0)
            {
                return new List<int>();
            }

            var lignes = panier.Lignes;

            var foreignDataIds = lignes.Select(l => l.ForeignDataId).ToList();
            var conditionIds = lignes.Select(l => l.ConditionId).ToList();

            var inventaireCartes = await _db.InventaireCartes
                .Where(i => foreignDataIds.Contains(i.ForeignDataId) && conditionIds.Contains(i.ConditionId))
                .ToListAsync();

            var ids = new List<int>();
            foreach (var ligne in lignes)
            {
                var ic = inventaireCartes.FirstOrDefault(i =>
                    i.ForeignDataId == ligne.ForeignDataId &&
                    i.EstFoil == ligne.EstFoil &&
                    i.ConditionId == ligne.ConditionId);
                if (ic != null)
                {
                    ids.Add(ic.Id);
                }
            }
            return ids;
        }
    }
}
