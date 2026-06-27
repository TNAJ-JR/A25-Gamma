using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Projet.Extensions;
using Projet.Models;
using System.Security.Claims;

namespace Projet.Data
{
    public static class RolesIntializer
    {
        public static async Task InitializeAsync(UserManager<ApplicationUser> userManager, RoleManager<IdentityRole> roleManager, ApplicationDBContext context)
        {
            if (userManager == null || roleManager == null) return;

            string[] roleNames = {
                Roles.Client,
                Roles.Gerant,
                Roles.Employe,
                Roles.Admin
            };

            // Création des rôles si nécessaires
            foreach (var roleName in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }
            var adminUser = await CreateUser(userManager, "admin@admin.com","Admin", "Admin", "Admin@123", Roles.Admin, context,
                new Adresse() { Numero = 1, Rue = "Principale", Ville = "Granby", CodePostal = "A1B 2C3" }, "Québec", "Canada");
            if (adminUser != null)
            {
                await AddRole(userManager, adminUser, Roles.Admin);
                await EnsureSeededClaim(userManager, adminUser);
            }
            await InitializeInventaire(context);

        }

        private static async Task<ApplicationUser?> CreateUser(
            UserManager<ApplicationUser> userManager,
            string email,string firstName, string lastName, string password,
            string role, ApplicationDBContext context, Adresse? adresse = null, string? province = null, string? pays = null)
        {
            try
            {
                var userTry = await userManager.FindByEmailAsync(email);
                if (userTry != null) return userTry;
            }
            catch (Exception)
            {
                return null;
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                Prenom = firstName,
                Nom = lastName
            };

            var result = await userManager.CreateAsync(user, password);
            if (!result.Succeeded)
            {
                throw new Exception($"Erreur lors de la création de l'utilisateur {email}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }

            if (role != Roles.Client)
            {
                if (adresse == null || province == null || pays == null)
                    throw new Exception("L'adresse (province et pays) est nécessaire pour créer un employé/gérant/admin");

                adresse = await adresse.AjoutDansProvincePaysValidationAsync(context, province, pays);

                context.Adresses.Add(adresse);
                await context.SaveChangesAsync();

                // Créer l'employé lié à cette adresse et à l'utilisateur
                var employe = new Employe
                {
                    UserId = user.Id,
                    AdresseId = adresse.Id
                };
                context.Employes.Add(employe);
                await context.SaveChangesAsync();
            }
            else
            {
                var client = new Client
                {
                    UserId = user.Id
                };
                context.Clients.Add(client);
                await context.SaveChangesAsync();

                if (adresse != null && province != null && pays != null)
                {
                    adresse = await adresse.AjoutDansProvincePaysValidationAsync(context, province, pays);
                    adresse.ClientId = client.Id;
                    context.Adresses.Add(adresse);
                    await context.SaveChangesAsync();
                }
            }
            return user;
        }

        public static async Task CreateTestUsers(UserManager<ApplicationUser> userManager, ApplicationDBContext context)
        {
            // Comptes seedés
            var clientUser = await CreateUser(userManager, "client@client.com", "Client", "Client", "Client@123", Roles.Client, context);
            if (clientUser != null)
            {
                await AddRole(userManager, clientUser, Roles.Client);
                await EnsureSeededClaim(userManager, clientUser);
            }

            var employeUser = await CreateUser(userManager, "employe@arenedesstrateges.com", "Employe", "Employe", "Employe@123", Roles.Employe, context,
                new Adresse() { Numero = 1, Rue = "Rue principale", Ville = "Granby", CodePostal = "A1B 2C3" }, "Québec", "Canada");
            if (employeUser != null)
            {
                await AddRole(userManager, employeUser, Roles.Employe);
                await EnsureSeededClaim(userManager, employeUser);
            }
            var gerantUser = await CreateUser(userManager, "gerant@arenedesstrateges.com", "Gerant", "Gerant", "Gerant@123", Roles.Gerant, context,
                new Adresse() { Numero = 2, Rue = "Rue principale", Ville = "Granby", CodePostal = "A1B 2C3" }, "Québec", "Canada");
            if (gerantUser != null)
            {
                await AddRole(userManager, gerantUser, Roles.Gerant);
                await EnsureSeededClaim(userManager, gerantUser);
            }
        }

        private static async Task AddRole(UserManager<ApplicationUser> userManager, ApplicationUser user, string role)
        {
            var roles = await userManager.GetRolesAsync(user);
            if (!roles.Contains(role))
            {
                await userManager.AddToRoleAsync(user, role);
            }
        }

        private static async Task EnsureSeededClaim(UserManager<ApplicationUser> userManager, ApplicationUser user)
        {
            var claims = await userManager.GetClaimsAsync(user);
            if (!claims.Any(c => c.Type == "seeded" && c.Value == "true"))
            {
                await userManager.AddClaimAsync(user, new Claim("seeded", "true"));
            }
        }

        // Plus d'initialisation d'inventaire ici
        private static async Task InitializeInventaire(ApplicationDBContext context)
        {
            if (!await context.Inventaires.AnyAsync())
            {
                var adresse = new Adresse
                {
                    Numero = 100,
                    Rue = "Avenue des Champs",
                    Ville = "Verdun",
                    CodePostal = "H3E 1A2",
                    ProvinceId = 1,
                    PaysId = 1
                };

                context.Adresses.Add(adresse);
                await context.SaveChangesAsync();

                var inventaire = new Inventaire
                {
                    Nom = "Verdun",
                    EstMagasin = true,
                    AdresseId = adresse.Id
                };

                context.Inventaires.Add(inventaire);
                await context.SaveChangesAsync();
            }
        }
    }
}
