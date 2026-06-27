using Projet.Data;
using Projet.Models;
using Projet.Models.Enums;
using Projet.Services.PanierService;
using Stripe;
using Stripe.Checkout;

namespace Projet.Services.Stripe
{
    public class StripeService : IStripeService
    {
        private readonly IConfiguration _configuration;
        private readonly IPanierService _panierService;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ApplicationDBContext _context;

        public StripeService(IConfiguration configuration, IPanierService panierService, IHttpContextAccessor httpContextAccessor, ApplicationDBContext context)
        {
            _configuration = configuration;
            _panierService = panierService;
            _httpContextAccessor = httpContextAccessor;
            _context = context;
        }
        public async Task<string> CreateCheckoutSessionAsync(Panier panier, MethodeReception methodeReception, int clientId, string clientEmail, int? adresseLivraisonId = null, int? adresseCueilletteId = null)
        {
            var inventairecCartesIds = await _panierService.GetInventaireIdsFromPanierAsync(panier);

            var tpsTaxRateId = _configuration["Taxes:TPSIdTauxTaxe"];
            var tvqTaxRateId = _configuration["Taxes:TVQIdTauxTaxe"];

            var lineItems = panier.Lignes.Select(l => new SessionLineItemOptions
            {
                PriceData = new SessionLineItemPriceDataOptions
                {
                    UnitAmount = (long)Math.Round(l.PrixUnitaire * 100),
                    Currency = "cad",
                    ProductData = new SessionLineItemPriceDataProductDataOptions
                    {
                        Name = $"{l.NomCarte} #{l.NumeroCarte}",
                        Description = l.EstFoil ? "Foil" : "Non Foil",
                    }
                },
                Quantity = l.Quantite,
                TaxRates = new List<string> { tpsTaxRateId!, tvqTaxRateId! }
            }).ToList();

            if (methodeReception == MethodeReception.Livraison)
            {
                int montantLivraisonGratuiteCents = _configuration.GetValue<int>("MontantMinLivraisonGratuite");
                int fraisLivraisonCents = _configuration.GetValue<int>("FraisLivraison");

                int sousTotalPanierCents = (int)Math.Round(panier.SousTotal * 100);

                long fraisLivraisonFinaux = sousTotalPanierCents < montantLivraisonGratuiteCents
                    ? fraisLivraisonCents
                    : 0;

                lineItems.Add(new SessionLineItemOptions
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        UnitAmount = fraisLivraisonFinaux,
                        Currency = "cad",
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = "Livraison standard",
                            Description = sousTotalPanierCents >= montantLivraisonGratuiteCents
                                ? "Livraison gratuite"
                                : "Frais de livraison"
                        }
                    },
                    Quantity = 1,
                    TaxRates = new List<string> { tpsTaxRateId!, tvqTaxRateId! }
                });
            }
            else
            {
                lineItems.Add(new SessionLineItemOptions
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        UnitAmount = 0,
                        Currency = "cad",
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = "Cueillette en magasin",
                            Description = "Aucun frais de livraison"
                        }
                    },
                    Quantity = 1,
                });
            }

            string baseUrl;
            if (_httpContextAccessor.HttpContext != null)
            {
                var request = _httpContextAccessor.HttpContext.Request;
                baseUrl = $"{request.Scheme}://{request.Host}{request.PathBase}";
            }
            else
            {
                var publicUrl = _configuration["AppSettings:PublicUrl"];
                var pathBase = _configuration["AppSettings:PathBase"] ?? "";
                baseUrl = $"{publicUrl}{pathBase}";
            }

            var sessionOptions = new SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },

                InvoiceCreation = new SessionInvoiceCreationOptions
                {
                    Enabled = true,
                },
                UiMode = "embedded",
                LineItems = lineItems,
                Mode = "payment",
                ReturnUrl = $"{baseUrl}/Checkout/Return?session_id={{CHECKOUT_SESSION_ID}}",
                CustomerEmail = clientEmail,
                Metadata = new Dictionary<string, string>
                    {
                        { "client_id", clientId.ToString() },
                        { "methode_reception", methodeReception.ToString() },
                        { "adresse_livraison_id", adresseLivraisonId?.ToString() ?? "" },
                        { "adresse_cueillette_id", adresseCueilletteId?.ToString() ?? "" },

                        //Données utilisées pour réduire les cartes de l'inventaire dans CheckoutController
                        { "inventaire_cartes_ids", string.Join(",", inventairecCartesIds) },
                        { "inventaire_cartes_quantites", string.Join(",", panier.Lignes.Select(l => l.Quantite)) },
                    },
                BrandingSettings = new SessionBrandingSettingsOptions
                {
                    DisplayName = "L'arène des stratèges",
                }
            };

            var service = new SessionService();
            var session = await service.CreateAsync(sessionOptions);

            return session.ClientSecret;
        }

        public async Task<string> CreateRefund(string paymentIntentId, int amount, string? reason = null)
        {
            if (string.IsNullOrEmpty(paymentIntentId))
                throw new ArgumentException("Le PaymentIntentId est requis", nameof(paymentIntentId));

            if (amount <= 0)
                throw new ArgumentException("Le montant du remboursement doit être supérieur à zéro", nameof(amount));

            try
            {
                var service = new RefundService();
                var options = new RefundCreateOptions
                {
                    PaymentIntent = paymentIntentId,
                    Amount = amount,
                    Reason = RefundReasons.RequestedByCustomer,
                };

                var refund = await service.CreateAsync(options);
                return refund.Id;
            }
            catch (StripeException ex)
            {
                // Gérer les erreurs spécifiques de Stripe
                throw new InvalidOperationException($"Erreur Stripe lors du remboursement : {ex.Message}", ex);
            }
        }
    }
}
