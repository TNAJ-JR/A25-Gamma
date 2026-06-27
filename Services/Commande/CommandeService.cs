using Microsoft.EntityFrameworkCore;
using Projet.Data;
using Projet.Models;
using Projet.Models.Enums;

namespace Projet.Services.Commande
{
    public class CommandeService : ICommandeService
    {
        private readonly ApplicationDBContext _db;


        public CommandeService(ApplicationDBContext db)
        {
            _db = db;
        }

        public async Task<Models.Commande> CreerCommandeMagasinAsync(
      string email,
      List<CommandeLigne> lignes,
      int montantTotalTTCCents)
        {
            email = email.Trim().ToLower();

            var user = await _db.Users
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email);

            if (user != null)
            {
                var employe = await _db.Employes
                    .FirstOrDefaultAsync(e => e.UserId == user.Id);

                if (employe != null &&
                    !string.IsNullOrWhiteSpace(employe.CourrielPersonnel) &&
                    employe.CourrielPersonnel.ToLower() == email)
                {
                    throw new InvalidOperationException(
                        "Un employé ne peut pas effectuer une commande avec son courriel personnel.");
                }
            }

            var commande = new Models.Commande
            {
                UserId = user?.Id,
                AdresseCourriel = email,
                MethodeReception = MethodeReception.EnMagasin,
                Statut = StatutCommande.EnAttenteDeTraitement,
                MontantTotal = montantTotalTTCCents,
                DateCreation = DateTime.UtcNow,
                Lignes = lignes
            };

            _db.Commandes.Add(commande);
            await _db.SaveChangesAsync();
            return commande;
        }

    
        public async Task<List<Models.Commande>> GetUserCommandesAsync(string userId)
        {
            return await _db.Commandes
                .Where(c => c.UserId == userId)
                .Include(c => c.Lignes)
                .OrderByDescending(c => c.DateCreation)
                .ToListAsync();
        }

        public async Task<Models.Commande?> GetCommandeByIdAsync(int id)
        {
            return await _db.Commandes
                .Include(c => c.Lignes)
                .Include(c => c.Remboursements)
                    .ThenInclude(r => r.RemboursementLignes)
                .Include(c => c.Employe)
                    .ThenInclude(e => e.User)
                .AsSplitQuery()
                .FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task UpdateAsync(Models.Commande commande)
        {
            _db.Commandes.Update(commande);
            await _db.SaveChangesAsync();
        }
    }
}
