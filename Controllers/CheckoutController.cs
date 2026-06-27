using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models;
using Projet.Models.Enums;
using Projet.Services.Commande;
using Projet.Services.Inventaire;
using Projet.Services.PanierService;
using Projet.Services.Stripe;
using Projet.ViewModels.Checkout;
using Projet.ViewModels.Paiement;
using Stripe;
using System.Security.Claims;

namespace Projet.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDBContext _context;
        private readonly IPanierService _panierService;
        private readonly IStripeService _stripeService;
        private readonly IConfiguration _configuration;
        private readonly IInventaireService _inventaireService;
        private readonly ICommandeService _commandeService;

        public CheckoutController(
            ApplicationDBContext context,
            IPanierService panierService,
            IStripeService stripeService,
            IConfiguration configuration,
            IInventaireService inventaireService,
            ICommandeService commandeService)
        {
            _context = context;
            _panierService = panierService;
            _stripeService = stripeService;
            _configuration = configuration;
            _inventaireService = inventaireService;
            _commandeService = commandeService;
        }

        public async Task<IActionResult> Index()
        {
            var panier = await _panierService.GetAsync();
            if (panier.Lignes == null || panier.Lignes.Count == 0)
                return RedirectToAction("Index", "Panier");

            var vm = await RemplirViewModelAsync(new CheckoutViewModel(), panier);

            return View(vm);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Payer(CheckoutViewModel vm)
        {
            if (!User.IsInRole(Roles.Client))
            {
                return Forbid();
            }

            var panier = await _panierService.GetAsync();
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var client = await _context.Clients
                .Include(c => c.Adresses)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            if (client == null)
                return BadRequest("Client introuvable.");

            var userEmail = User.FindFirst(ClaimTypes.Email)?.Value
                            ?? (await _context.Users.FindAsync(userId))?.Email;

            if (string.IsNullOrEmpty(userEmail))
                return BadRequest("Email introuvable.");

            if (vm.MethodeReception == 0)
                ModelState.AddModelError("", "Veuillez sélectionner une méthode de réception");

            if (vm.MethodeReception == MethodeReception.Cueillette && vm.AdresseCueilletteId == null)
                ModelState.AddModelError("", "Veuillez sélectionner une adresse de ramassage.");

            if (vm.MethodeReception == MethodeReception.Livraison && vm.AdresseLivraisonId == null)
                ModelState.AddModelError("", "Veuillez sélectionner une adresse de livraison.");

            if (panier.SousTotal < 0.50)
                ModelState.AddModelError("", "Le montant minimal d'une commande est de 0,50 $.");

            if (!ModelState.IsValid)
            {
                vm = await RemplirViewModelAsync(vm, panier);
                return View("Index", vm);
            }

            // Sauvegarder la dernière adresse de livraison sélectionnée
            if (vm.MethodeReception == MethodeReception.Livraison && vm.AdresseLivraisonId.HasValue)
            {
                client.DerniereAdresseLivraisonId = vm.AdresseLivraisonId.Value;
                await _context.SaveChangesAsync();
            }

            try
            {
                var clientSecret = await _stripeService.CreateCheckoutSessionAsync(
                    panier,
                    vm.MethodeReception,
                    client.Id,
                    userEmail,
                    vm.AdresseLivraisonId,
                    vm.AdresseCueilletteId
                );

                TempData["ClientSecret"] = clientSecret;
                TempData["MethodeReception"] = vm.MethodeReception.ToString();
                TempData["AdresseLivraisonId"] = vm.AdresseLivraisonId;
                TempData["AdresseCueilletteId"] = vm.AdresseCueilletteId;

                return RedirectToAction("Paiement");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Erreur lors de la création de la session de paiement: {ex.Message}");
                vm = await RemplirViewModelAsync(vm, panier);
                return View("Index", vm);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PayerEnMagasin(CheckoutViewModel vm)
        {
            if (User.IsInRole(Roles.Client))
            {
                return Forbid();
            }

            var panier = await _panierService.GetAsync();

            if (string.IsNullOrEmpty(vm.EmailClient))
            {
                ModelState.AddModelError(nameof(vm.EmailClient), "Une adresse courriel est requise.");
                await RemplirViewModelAsync(vm, panier);
                return View("Index", vm);
            }

            if (!ModelState.IsValid)
            {
                await RemplirViewModelAsync(vm, panier);
                return View("Index", vm);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var employe = await _context.Employes
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.UserId == userId);

            if (employe != null &&
                !string.IsNullOrWhiteSpace(employe.CourrielPersonnel) &&
                vm.EmailClient.Trim().ToLower() == employe.CourrielPersonnel.Trim().ToLower())
            {
                ModelState.AddModelError(nameof(vm.EmailClient),
                    "Vous ne pouvez pas utiliser votre courriel personnel pour passer une commande.");

                await RemplirViewModelAsync(vm, panier);
                return View("Index", vm);
            }

            decimal tpsRate = _configuration.GetValue<decimal>("Taxes:TPS") / 100m;
            decimal tvqRate = _configuration.GetValue<decimal>("Taxes:TVQ") / 100m;

            var foreignDataIds = panier.Lignes.Select(l => l.ForeignDataId).Distinct().ToList();
            var conditionIds = panier.Lignes.Select(l => l.ConditionId).Distinct().ToList();

            var foreignDataDict = await _context.ForeignData
                .Where(fd => foreignDataIds.Contains(fd.Id))
                .Include(fd => fd.Langue)
                .ToDictionaryAsync(fd => fd.Id, fd => fd.Langue?.Nom ?? string.Empty);

            var conditionDict = await _context.Conditions
                .Where(c => conditionIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.Nom);

            var lignes = panier.Lignes.Select(l =>
            {
                var condition = conditionDict.TryGetValue(l.ConditionId, out var condNom)
                    ? condNom
                    : string.Empty;

                var langue = foreignDataDict.TryGetValue(l.ForeignDataId, out var nom)
                    ? nom
                    : string.Empty;

                int prixUnitaireCents = (int)Math.Round(l.PrixUnitaire * 100);
                decimal prixAvecTaxes = (decimal)l.PrixUnitaire * (1 + tpsRate + tvqRate);
                int prixUnitaireAvecTaxesCents = (int)Math.Round(prixAvecTaxes * 100);

                return new CommandeLigne
                {
                    ForeignDataId = l.ForeignDataId,
                    NomCarte = l.NomCarte,
                    NumeroCarte = l.NumeroCarte,
                    ConditionCarte = condition,
                    EstFoil = l.EstFoil,
                    Langue = langue,
                    Quantite = l.Quantite,
                    PrixUnitaire = prixUnitaireCents,
                    PrixUnitaireAvecTaxes = prixUnitaireAvecTaxesCents,
                    UrlImage = l.UrlImage
                };
            }).ToList();

            decimal totalTTC = (decimal)panier.SousTotal * (1 + tpsRate + tvqRate);
            int totalTTCCents = (int)Math.Round(totalTTC * 100);

            var commande = await _commandeService.CreerCommandeMagasinAsync(
                vm.EmailClient.Trim(),
                lignes,
                totalTTCCents
            );

            var inventaireIds = await _panierService.GetInventaireIdsFromPanierAsync(panier);
            var quantites = panier.Lignes.Select(l => l.Quantite).ToList();

            for (int i = 0; i < inventaireIds.Count; i++)
            {
                await _inventaireService.ReduceInventoryAsync(inventaireIds[i], quantites[i]);
            }

            await _panierService.ViderAsync();

            TempData["MagasinCommandeId"] = commande.Id;

            return RedirectToAction("Success");
        }


        [HttpGet]
        public IActionResult Paiement()
        {
            var clientSecret = TempData["ClientSecret"]?.ToString();

            if (string.IsNullOrEmpty(clientSecret))
                return RedirectToAction("Index");

            ViewBag.ClientSecret = clientSecret;
            ViewBag.PublishableKey = _configuration["StripeSettings:PublishableKey"];

            return View();
        }

        [HttpGet]
        public IActionResult Return(string session_id)
        {
            if (string.IsNullOrEmpty(session_id))
                return RedirectToAction("Index");

            ViewBag.SessionId = session_id;
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> SessionStatus(string? session_id)
        {
            if (string.IsNullOrEmpty(session_id))
                return BadRequest("ID de session invalide.");

            try
            {
                var sessionService = new Stripe.Checkout.SessionService();
                var session = await sessionService.GetAsync(session_id);

                return Json(new
                {
                    status = session.Status,
                    customer_email = session.CustomerDetails?.Email,
                });
            }
            catch (Exception ex)
            {
                return BadRequest($"Erreur lors de la récupération du statut de la session: {ex.Message}");
            }
        }

        [HttpGet]
        public async Task<IActionResult> Success(string session_id)
        {
            if (string.IsNullOrEmpty(session_id))
            {
                var cmdIdObj = TempData["MagasinCommandeId"];

                if (cmdIdObj is int cmdId)
                {
                    var commande = await _commandeService.GetCommandeByIdAsync(cmdId);
                    if (commande != null)
                    {
                        ViewBag.IsMagasin = true;
                        ViewBag.CommandeId = commande.Id;
                        ViewBag.CustomerEmail = commande.AdresseCourriel;
                        ViewBag.MethodeReception = commande.MethodeReception;
                        ViewBag.AdresseId = commande.AdresseId;
                    }
                }

                return View();
            }

            try
            {
                var sessionService = new Stripe.Checkout.SessionService();

                var session = await sessionService.GetAsync(session_id, new Stripe.Checkout.SessionGetOptions
                {
                    Expand = new List<string>
                    {
                        "payment_intent",
                        "payment_intent.charges"
                    }
                });

                if (session.PaymentStatus == "paid")
                {
                    var panier = await _panierService.GetAsync();

                    var inventaireIds = await _panierService.GetInventaireIdsFromPanierAsync(panier);

                    var quantitesString = session.Metadata["inventaire_cartes_quantites"];
                    var quantites = quantitesString
                        .Split(',', StringSplitOptions.RemoveEmptyEntries)
                        .Select(int.Parse)
                        .ToList();

                    for (int i = 0; i < inventaireIds.Count; i++)
                    {
                        int inventaireId = inventaireIds[i];
                        int quantiteAchetee = quantites[i];
                        await _inventaireService.ReduceInventoryAsync(inventaireId, quantiteAchetee);
                    }

                    var methodeReception = MethodeReception.Cueillette;
                    if (session.Metadata.TryGetValue("methode_reception", out var methodeReceptionString))
                    {
                        Enum.TryParse(methodeReceptionString, out methodeReception);
                    }

                    var commandeCree = await CreerCommandeAsync(session, panier, methodeReception);

                    await _panierService.ViderAsync();

                    ViewBag.SessionId = session_id;
                    ViewBag.AmountTotal = session.AmountTotal / 100m;
                    ViewBag.CustomerEmail = session.CustomerDetails?.Email;
                    ViewBag.MethodeReception = methodeReception;

                    var chargeId = session.PaymentIntent?.LatestChargeId;
                    var service = new ChargeService();
                    Charge charge = service.Get(chargeId);
                    ViewBag.ReceiptUrl = charge.ReceiptUrl;

                    return View();
                }

                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Erreur lors de la vérification du paiement: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        private async Task<Commande> CreerCommandeAsync(
            Stripe.Checkout.Session session,
            Panier panier,
            MethodeReception methodeReception)
        {
            //Vérifier si la commande existe déjà dans la base de données
            var existingCommande = await _context.Commandes
                .FirstOrDefaultAsync(c => c.PaymentIntentId == session.PaymentIntentId);

            if (existingCommande != null)
            {
                return existingCommande;
            }

            int adresseId = 0;
            //Récupérer l'Id d'adresse de cueillette ou de livraison
            session.Metadata.TryGetValue("adresse_livraison_id", out var adresseLivraisonId);
            session.Metadata.TryGetValue("adresse_cueillette_id", out var adresseCueilletteId);

            if (methodeReception == MethodeReception.Livraison)
            {
                adresseId = int.Parse(adresseLivraisonId!);
            }

            if (methodeReception == MethodeReception.Cueillette)
            {
                adresseId = int.Parse(adresseCueilletteId!);
            }

            double tpsRate = _configuration.GetValue<double>("Taxes:TPS") / 100; //Ex. 0.05 pour 5%
            double tvqRate = _configuration.GetValue<double>("Taxes:TVQ") / 100; //Ex. 0.09975 pour 9.975%
            double tauxTotal = tpsRate + tvqRate; //Ex. 0.14975 pour 14.975%

            int montantMinLivraisonGratuite = _configuration.GetValue<int>("MontantMinLivraisonGratuite");
            int fraisLivraison = _configuration.GetValue<int>("FraisLivraison");

            int sousTotalPanierCents = (int)Math.Round(panier.SousTotal * 100);

            //Ajouter les frais de livraison si applicable
            bool ajouterFraisLivraison = methodeReception == MethodeReception.Livraison
                && sousTotalPanierCents < montantMinLivraisonGratuite;

            int fraisLivraisonFinaux = ajouterFraisLivraison ? fraisLivraison : 0;

            string? receipt = null;

            if (session.PaymentIntent?.LatestChargeId != null)
            {
                var chargeService = new ChargeService();
                var charge = await chargeService.GetAsync(session.PaymentIntent.LatestChargeId);
                receipt = charge.ReceiptUrl;
            }

            var commande = new Commande
            {
                UserId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
                AdresseCourriel = session.CustomerDetails?.Email ?? string.Empty,
                MethodeReception = methodeReception,
                AdresseId = adresseId,
                Statut = StatutCommande.EnAttenteDeTraitement,
                ReceiptUrl = receipt,
                FraisLivraison = fraisLivraisonFinaux,
                MontantTotal = (int)session.AmountTotal,
                TauxTaxes = tauxTotal,
                DateCreation = DateTime.UtcNow,
                PaymentIntentId = session.PaymentIntentId ?? string.Empty,

                Lignes = panier.Lignes.Select(l =>
                {
                    var condition = _context.Conditions
                        .FirstOrDefault(c => c.Id == l.ConditionId)?.Nom ?? string.Empty;

                    int prixHorsTaxesCents = (int)Math.Round(l.PrixUnitaire * 100);

                    decimal prixAvecTaxes = (decimal)l.PrixUnitaire * (1 + (decimal)tauxTotal);
                    int prixAvecTaxesCents = (int)Math.Round(prixAvecTaxes * 100);

                    var langue = _context.ForeignData
                        .Where(fd => fd.Id == l.ForeignDataId)
                        .Select(fd => fd.Langue)
                        .FirstOrDefault();

                    return new CommandeLigne
                    {
                        ForeignDataId = l.ForeignDataId,
                        InventaireCarteId = l.InventaireCarteId,
                        NomCarte = l.NomCarte,
                        NumeroCarte = l.NumeroCarte,
                        EstFoil = l.EstFoil,
                        ConditionCarte = condition,
                        Quantite = l.Quantite,
                        PrixUnitaire = prixHorsTaxesCents,
                        PrixUnitaireAvecTaxes = prixAvecTaxesCents,
                        UrlImage = l.UrlImage,
                        Langue = langue!.Nom
                    };

                }).ToList(),
            };

            _context.Commandes.Add(commande);
            await _context.SaveChangesAsync();
            return commande;
        }

        private async Task<CheckoutViewModel> RemplirViewModelAsync(CheckoutViewModel vm, Panier panier)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var client = await _context.Clients
                .Include(c => c.Adresses)
                    .ThenInclude(a => a.Province)
                .Include(c => c.Adresses)
                    .ThenInclude(a => a.Pays)
                .Include(c => c.DerniereAdresseLivraison)
                .FirstOrDefaultAsync(c => c.UserId == userId);

            vm.AdressesUtilisateur = client?.Adresses.ToList() ?? new();

            // Pré-sélectionner la dernière adresse utilisée si disponible
            if (client?.DerniereAdresseLivraisonId != null &&
                vm.AdressesUtilisateur.Any(a => a.Id == client.DerniereAdresseLivraisonId))
            {
                vm.AdresseLivraisonId = client.DerniereAdresseLivraisonId;
            }

            vm.AdressesMagasin = await _context.Inventaires
                .Where(i => i.EstMagasin)
                .Include(i => i.Adresse)
                    .ThenInclude(a => a!.Province)
                .Include(i => i.Adresse)
                    .ThenInclude(a => a!.Pays)
                .Select(i => i.Adresse!)
                .ToListAsync();

            var conditionsIds = panier.Lignes.Select(l => l.ConditionId).Distinct().ToList();

            var conditions = await _context.Conditions
                .Where(c => conditionsIds.Contains(c.Id))
                .ToDictionaryAsync(c => c.Id, c => c.Nom);

            vm.LignesPanier = panier.Lignes.Select(l => new CheckoutLignePanierViewModel
            {
                NomCarte = l.NomCarte,
                NumeroCarte = l.NumeroCarte,
                EstFoil = l.EstFoil,
                Quantite = l.Quantite,
                PrixUnitaire = (decimal)l.PrixUnitaire,
                PrixLigne = (decimal)l.SousTotal,
                Condition = conditions[l.ConditionId]
            }).ToList();

            if (!User.IsInRole(Roles.Client))
            {
                decimal TpsRate = _configuration.GetValue<decimal>("Taxes:TPS") / 100m;
                decimal TvqRate = _configuration.GetValue<decimal>("Taxes:TVQ") / 100m;

                vm.Tps = vm.SousTotal * TpsRate;
                vm.Tvq = vm.SousTotal * TvqRate;
                vm.Total = vm.SousTotal + vm.Tps + vm.Tvq;
            }

            return vm;
        }
    }
}
