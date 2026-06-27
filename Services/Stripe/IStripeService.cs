using Projet.Models;
using Projet.Models.Enums;

namespace Projet.Services.Stripe
{
    public interface IStripeService
    {
        Task<string> CreateCheckoutSessionAsync(Panier panier, MethodeReception methodeReception, int clientId, string clientEmail, int? adresseLivraisonId = null, int? adresseCueilletteId = null);
        Task<string> CreateRefund(string paymentIntentId, int amount, string? reason = null);
    }
}
