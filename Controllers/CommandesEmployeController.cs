using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Helpers;
using Projet.Models;
using Projet.Models.Enums;
using Projet.Services.Commande;
using Projet.Services.Inventaire;
using Projet.Services.Stripe;
using Projet.ViewModels.Commande;
using System.Security.Claims;

namespace Projet.Controllers
{
    [Authorize(Roles = $"{Roles.Admin},{Roles.Gerant},{Roles.Employe}")]
    public class CommandesEmployeController : Controller
    {
        private readonly ApplicationDBContext _context;
        private readonly ICommandeService _commandeService;
        private readonly IStripeService _stripeService;
        private readonly IInventaireService _inventaireService;

        public CommandesEmployeController(ApplicationDBContext context, ICommandeService commandeService, IStripeService stripeService, IInventaireService inventaireService)
        {
            _context = context;
            _commandeService = commandeService;
            _stripeService = stripeService;
            _inventaireService = inventaireService;
        }


        public async Task<IActionResult> Index(
            string? statutFilter,
            string? methodeFilter,
            string? emailFilter,
            decimal? minMontant,
            decimal? maxMontant,
            int page = 1,
            int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize <= 0 || pageSize > 100) pageSize = 20;
            
            var query = _context.Commandes
                .Include(c => c.Employe)
                .AsQueryable();

            if (!string.IsNullOrEmpty(statutFilter) && int.TryParse(statutFilter, out int statut))
                query = query.Where(c => (int)c.Statut == statut);

            if (!string.IsNullOrEmpty(methodeFilter) && int.TryParse(methodeFilter, out int methode))
                query = query.Where(c => (int)c.MethodeReception == methode);

            if (!string.IsNullOrEmpty(emailFilter))
                query = query.Where(c => c.AdresseCourriel.Contains(emailFilter));

            if (minMontant.HasValue)
            {
                int minMontantCents = (int)Math.Round(minMontant.Value * 100);
                query = query.Where(c => c.MontantTotal >= minMontantCents);
            }

            if (maxMontant.HasValue)
            {
                int maxMontantCents = (int)Math.Round(maxMontant.Value * 100);
                query = query.Where(c => c.MontantTotal <= maxMontantCents);
            }

            // Calculer le total avant la pagination
            var total = await query.CountAsync();
            var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var commandes = await query
                .OrderByDescending(c => c.DateCreation)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            ViewBag.Page = page;
            ViewBag.PageSize = pageSize;
            ViewBag.Total = total;
            ViewBag.TotalPages = totalPages;
            ViewBag.StatutFilter = statutFilter;
            ViewBag.MethodeFilter = methodeFilter;
            ViewBag.EmailFilter = emailFilter;
            ViewBag.MinMontant = minMontant;
            ViewBag.MaxMontant = maxMontant;

            return View(commandes);
        }

        [HttpGet]
        public async Task<IActionResult> Remboursement(int id)
        {
            var vm = await RemplirRemboursementViewModelAsync(id);
            if (vm == null) return NotFound();

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EffectuerRemboursement(RemboursementViewModel vm)
        {
            if (!vm.Lignes.Any(l => l.QuantiteARembourser > 0))
            {
                ModelState.AddModelError(string.Empty, "Aucune quantité à rembourser n'a été spécifiée.");
                var filledVm = await RemplirRemboursementViewModelAsync(vm.CommandeId);
                return View("Remboursement", filledVm);
            }

            if (!ModelState.IsValid)
            {
                var filledVm = await RemplirRemboursementViewModelAsync(vm.CommandeId);
                return View("Remboursement", filledVm);
            }

            var commande = await _commandeService.GetCommandeByIdAsync(vm.CommandeId);
            if (commande == null)
            {
                return NotFound();
            }

            //Récupérer l'EmployeId 
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employeId = await _context.Employes
                .Where(e => e.UserId == userId)
                .Select(e => e.Id)
                .FirstOrDefaultAsync();

            commande.EmployeId = employeId;

            //Récupérer seulement les lignes ayant une quantité à rembourser
            var lignesARembourser = vm.Lignes.Where(l => l.QuantiteARembourser > 0).ToList();
            var remboursementLignes = new List<RemboursementLigne>();
            var montantTotal = 0;

            foreach (var ligneVM in lignesARembourser)
            {
                var commandeLigne = commande.Lignes.FirstOrDefault(l => l.Id == ligneVM.CommandeLigneId);
                if (commandeLigne == null)
                {
                    ModelState.AddModelError(string.Empty, $"Ligne de commande introuvable pour {ligneVM.NomCarte}.");
                    var filledVm = await RemplirRemboursementViewModelAsync(vm.CommandeId);
                    return View("Remboursement", filledVm);
                }

                //Calculer la quantité déjà remboursée
                var quantiteDejaRemboursee = commande.Remboursements?
                    .SelectMany(r => r.RemboursementLignes)
                    .Where(rl => rl.CommandeLigneId == commandeLigne.Id)
                    .Sum(rl => rl.QuantiteRemboursee) ?? 0;

                var quantiteRestante = commandeLigne.Quantite - quantiteDejaRemboursee;

                if (ligneVM.QuantiteARembourser > quantiteRestante)
                {
                    ModelState.AddModelError(string.Empty, $"Quantité invalide pour {commandeLigne.NomCarte} (max: {quantiteRestante}).");
                    var filledVm = await RemplirRemboursementViewModelAsync(vm.CommandeId);
                    return View("Remboursement", filledVm);
                }

                var montantLigne = ligneVM.QuantiteARembourser * commandeLigne.PrixUnitaireAvecTaxes;
                montantTotal += montantLigne;

                remboursementLignes.Add(new RemboursementLigne
                {
                    CommandeLigneId = commandeLigne.Id,
                    QuantiteRemboursee = ligneVM.QuantiteARembourser,
                    MontantRembourse = montantLigne
                });

                //Remettre la carte en inventaire
                var inventaireCarteId = _context.CommandeLignes
                    .Where(cl => cl.Id == commandeLigne.Id)
                    .Select(cl => cl.InventaireCarteId)
                    .FirstOrDefault();

                await _inventaireService.AddToInventoryAsync(inventaireCarteId, ligneVM.QuantiteARembourser);
            }

            var estDernierRemboursement = VerifierSiDernierRemboursement(commande, remboursementLignes);

            if (estDernierRemboursement)
            {
                //Rembourser la balance du montant de la commande
                //Récupérer les montants des remboursements précédents
                var montantTotalDejaRembourse = _context.Remboursements
                    .Where(r => r.CommandeId == commande.Id)
                    .Sum(r => r.Montant);

                //Calculer le montant restant à rembourser
                var montantRestantARembourser = commande.MontantTotal - montantTotalDejaRembourse;
                montantTotal = montantRestantARembourser;

                //Si la commande est une livraison complétée, rembourser tout moins les frais de livraison avec taxes
                if ((commande.Statut == StatutCommande.Completee || commande.Statut == StatutCommande.EnTransit) && commande.MethodeReception == MethodeReception.Livraison)
                {
                    int fraisLivraisonAvecTaxes = (int)Math.Round(commande.FraisLivraison * (1 + commande.TauxTaxes));
                    montantTotal -= fraisLivraisonAvecTaxes;
                    commande.Statut = StatutCommande.RembourseeCompletement;
                }
                else
                {
                    commande.Statut = StatutCommande.RembourseeCompletement;
                }
            }

            //Remboursement Stripe
            var stripeRefundId = string.Empty;
            if (commande.PaymentIntentId != "")
            {
                try
                {
                    stripeRefundId = await _stripeService.CreateRefund(commande.PaymentIntentId, montantTotal, vm.Raison);
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError(string.Empty, $"Erreur lors du remboursement Stripe : {ex.Message}");
                    var filledVm = await RemplirRemboursementViewModelAsync(vm.CommandeId);
                    return View("Remboursement", filledVm);
                }

            }

            var remboursement = new Remboursement
            {
                CommandeId = commande.Id,
                EmployeId = employeId,
                Montant = montantTotal,
                Raison = vm.Raison,
                DateRemboursement = DateTime.Now,
                StripeRefundId = stripeRefundId,
                RemboursementLignes = remboursementLignes
            };

            _context.Remboursements.Add(remboursement);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Remboursement effectué avec succès.";
            return RedirectToAction(nameof(Details), new { id = vm.CommandeId });

        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var commande = await _commandeService.GetCommandeByIdAsync(id);
            if (commande == null) return NotFound();


            //Affichage de l'adresse de livraison ou succursale dans les détails d'une commande
            if (commande.MethodeReception == MethodeReception.Livraison || commande.MethodeReception == MethodeReception.Cueillette)
            {
                var adresse = await _context.Adresses
                    .Include(a => a.Province)
                    .Include(a => a.Pays)
                    .Where(a => a.Id == commande.AdresseId)
                    .FirstOrDefaultAsync();

                string appartement = string.IsNullOrWhiteSpace(adresse!.Appartement.ToString())
                       ? ""
                       : $" - {adresse.Appartement},";

                ViewBag.AdresseString =
                    $"{adresse.Numero}{appartement} {adresse.Rue}, " +
                    $"{adresse.Ville}, {adresse.Province?.Name}, {adresse.Pays?.Name}";
            }

            //Affichage des quantités remboursées
            var quantitesRemboursees = new Dictionary<int, int>();

            foreach (var ligne in commande.Lignes)
            {
                var quantiteRemboursee = commande.Remboursements?
                    .SelectMany(r => r.RemboursementLignes)
                    .Where(rl => rl.CommandeLigneId == ligne.Id)
                    .Sum(rl => rl.QuantiteRemboursee) ?? 0;

                quantitesRemboursees[ligne.Id] = quantiteRemboursee;
            }

            ViewBag.QuantitesRemboursees = quantitesRemboursees;

            return View(commande);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AvancerStatut(int id)
        {
            var commande = await _commandeService.GetCommandeByIdAsync(id);
            if (commande == null) return NotFound();

            var next = GetNextStatus(commande);

            if (next != null)
            {
                commande.Statut = next.Value;

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var employe = await _context.Employes
                    .FirstOrDefaultAsync(e => e.UserId == userId);
                if (employe == null)
                {
                    return Unauthorized();
                }
                commande.EmployeId = employe.Id;

                await _commandeService.UpdateAsync(commande);

                TempData["StatusMessage"] =
                    $"Statut avancé à : {commande.Statut.GetDisplayName()}";
            }

            return RedirectToAction("Details", new { id });
        }

        private bool VerifierSiDernierRemboursement(Commande commande, List<RemboursementLigne> nouvellesLignes)
        {
            foreach (var commandeLigne in commande.Lignes)
            {
                var quantiteDejaRemboursee = commande.Remboursements?
                    .SelectMany(r => r.RemboursementLignes)
                    .Where(rl => rl.CommandeLigneId == commandeLigne.Id)
                    .Sum(rl => rl.QuantiteRemboursee) ?? 0;

                var quantiteNouveauRemboursement = nouvellesLignes
                    .Where(rl => rl.CommandeLigneId == commandeLigne.Id)
                    .Sum(rl => rl.QuantiteRemboursee);

                var quantiteTotaleRemboursee = quantiteDejaRemboursee + quantiteNouveauRemboursement;

                if (quantiteTotaleRemboursee != commandeLigne.Quantite)
                {
                    return false;
                }
            }

            commande.EstTotalementRemboursee = true;

            return true;
        }

        private StatutCommande? GetNextStatus(Commande commande)
        {
            var current = commande.Statut;

            if (commande.MethodeReception == MethodeReception.Cueillette)
            {
                return current switch
                {
                    StatutCommande.EnAttenteDeTraitement => StatutCommande.EnPreparation,
                    StatutCommande.EnPreparation => StatutCommande.PretAuRamassage,
                    StatutCommande.PretAuRamassage => StatutCommande.Completee,
                    _ => null
                };
            }

            if (commande.MethodeReception == MethodeReception.Livraison)
            {
                return current switch
                {
                    StatutCommande.EnAttenteDeTraitement => StatutCommande.EnPreparation,
                    StatutCommande.EnPreparation => StatutCommande.EnTransit,
                    StatutCommande.EnTransit => StatutCommande.Completee,
                    _ => null
                };
            }

            if (commande.MethodeReception == MethodeReception.EnMagasin)
            {
                return null;
            }

            return null;
        }

        private async Task<RemboursementViewModel?> RemplirRemboursementViewModelAsync(int commandeId)
        {
            var commande = await _commandeService.GetCommandeByIdAsync(commandeId);
            if (commande == null) return null;

            //Récupérer l'EmployeId du dernier remboursement 
            var dernierEmploye = await _context.Remboursements
                .Where(r => r.CommandeId == commande.Id)
                .OrderByDescending(r => r.DateRemboursement)
                .Select(r => new
                {
                    r.EmployeId,
                    NomComplet = r.Employe.User.Prenom + " " + r.Employe.User.Nom
                })
                .FirstOrDefaultAsync();

            var vm = new RemboursementViewModel
            {
                CommandeId = commande.Id,
                MethodeReception = commande.MethodeReception,
                Statut = commande.Statut,
                DernierEmployeNom = dernierEmploye?.NomComplet
            };

            foreach (var ligne in commande.Lignes)
            {
                var quantiteRemboursee = commande.Remboursements?
                    .SelectMany(r => r.RemboursementLignes)
                    .Where(rl => rl.CommandeLigneId == ligne.Id)
                    .Sum(rl => rl.QuantiteRemboursee) ?? 0;

                vm.Lignes.Add(new LigneRemboursementViewModel
                {
                    CommandeLigneId = ligne.Id,
                    NomCarte = ligne.NomCarte,
                    NumeroCarte = ligne.NumeroCarte,
                    Langue = ligne.Langue,
                    Condition = ligne.ConditionCarte,
                    EstFoil = ligne.EstFoil,
                    UrlImage = ligne.UrlImage,
                    QuantiteComandee = ligne.Quantite,
                    QuantiteDejaRemboursee = quantiteRemboursee,
                    PrixUnitaireAvecTaxes = ligne.PrixUnitaireAvecTaxes,
                    QuantiteARembourser = 0
                });
            }

            return vm;
        }


    }
}
