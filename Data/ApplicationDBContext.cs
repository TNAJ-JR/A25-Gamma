using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Projet.Models;
using Projet.Models.Carte;

namespace Projet.Data
{
    public class ApplicationDBContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDBContext(DbContextOptions<ApplicationDBContext> options)
            : base(options)
        {
        }

        // Cartes & Inventaire
        public DbSet<CarteJeu> CarteJeux { get; set; }
        public DbSet<Artiste> Artistes { get; set; }
        public DbSet<Langue> Langues { get; set; }
        public DbSet<Serie> Series { get; set; }
        public DbSet<Models.Carte.Type> Types { get; set; }
        public DbSet<SousType> SousTypes { get; set; }
        public DbSet<SuperType> SuperTypes { get; set; }
        public DbSet<Rarete> Raretes { get; set; }
        public DbSet<Condition> Conditions { get; set; }
        public DbSet<ForeignData> ForeignData { get; set; }
        public DbSet<Inventaire> Inventaires { get; set; }
        public DbSet<InventaireCarte> InventaireCartes { get; set; }

        // Utilisateurs & Adresses
        public DbSet<ApplicationUser> ApplicationUsers { get; set; }
        public DbSet<Employe> Employes { get; set; }
        public DbSet<Client> Clients { get; set; }
        public DbSet<Adresse> Adresses { get; set; }
        public DbSet<Pays> Pays { get; set; }
        public DbSet<Province> Provinces { get; set; }

        // Panier
        public DbSet<Panier> Paniers => Set<Panier>();
        public DbSet<PanierLigne> PanierLignes => Set<PanierLigne>();

        // Promotions
        public DbSet<Promotion> Promotions { get; set; }
        public DbSet<ForeignDataPromotion> ForeignDataPromotion { get; set; }

        // Commandes
        public DbSet<Commande> Commandes { get; set; }
        public DbSet<CommandeLigne> CommandeLignes { get; set; }
        public DbSet<Remboursement> Remboursements { get; set; }
        public DbSet<RemboursementLigne> RemboursementLignes { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // ---- Relations Utilisateurs ----
            modelBuilder.Entity<Employe>()
                .HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<Employe>(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Client>()
                .HasOne(c => c.User)
                .WithOne()
                .HasForeignKey<Client>(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // ---- Relations Adresses ----
            modelBuilder.Entity<Adresse>()
                .HasOne(a => a.Pays)
                .WithMany(p => p.Adresses)
                .HasForeignKey(a => a.PaysId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Adresse>()
                .HasOne(a => a.Province)
                .WithMany(p => p.Adresses)
                .HasForeignKey(a => a.ProvinceId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Adresse>()
                .HasOne(a => a.Client)
                .WithMany(c => c.Adresses)
                .HasForeignKey(a => a.ClientId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Employe>()
                .HasOne(e => e.Adresse)
                .WithOne(a => a.Employe)
                .HasForeignKey<Employe>(e => e.AdresseId)
                .OnDelete(DeleteBehavior.Restrict);

            // ---- Panier ----
            modelBuilder.Entity<Panier>(e =>
            {
                e.ToTable("Paniers");
                e.HasKey(p => p.Id);

                e.HasOne(p => p.User)
                 .WithMany()
                 .HasForeignKey(p => p.UserId)
                 .OnDelete(DeleteBehavior.Restrict);

                e.HasMany(p => p.Lignes)
                 .WithOne(l => l.Panier!)
                 .HasForeignKey(l => l.PanierId)
                 .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<PanierLigne>(e =>
            {
                e.ToTable("PanierLignes");

                e.HasKey(l => l.Id);

                e.HasIndex(l => l.LigneId).IsUnique();
                e.HasIndex(l => new { l.PanierId });
                e.HasIndex(l => new { l.ForeignDataId, l.NumeroCarte, l.EstFoil, l.ConditionId });
            });

            // ---- Commande ----
            modelBuilder.Entity<Commande>(e =>
            {
                e.ToTable("Commandes");
                e.HasKey(c => c.Id);

                e.HasOne(c => c.User)
                  .WithMany()
                  .HasForeignKey(c => c.UserId)
                  .OnDelete(DeleteBehavior.Cascade);

                e.HasMany(c => c.Lignes)
                  .WithOne(l => l.Commande!)
                  .HasForeignKey(l => l.CommandeId)
                  .OnDelete(DeleteBehavior.Cascade);

                e.HasOne(c => c.Employe)
                 .WithMany()
                 .HasForeignKey(c => c.EmployeId)
                 .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<CommandeLigne>(e =>
            {
                e.ToTable("CommandeLignes");

                e.HasKey(l => l.Id);

                e.HasIndex(l => new { l.CommandeId });
            });

            // ---- Remboursement ----
            modelBuilder.Entity<RemboursementLigne>()
                .HasOne(rl => rl.Remboursement)
                .WithMany(r => r.RemboursementLignes)
                .HasForeignKey(rl => rl.RemboursementId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<RemboursementLigne>()
                .HasOne(rl => rl.CommandeLigne)
                .WithMany()
                .HasForeignKey(rl => rl.CommandeLigneId)
                .OnDelete(DeleteBehavior.Restrict);

            // ---- Promotion ----
            modelBuilder.Entity<ForeignDataPromotion>()
                .HasKey(pfd => new { pfd.PromotionId, pfd.ForeignDataId });

            modelBuilder.Entity<ForeignDataPromotion>()
                .HasOne(pfd => pfd.Promotion)
                .WithMany(p => p.PromotionForeignDatas)
                .HasForeignKey(pfd => pfd.PromotionId);

            modelBuilder.Entity<ForeignDataPromotion>()
                .HasOne(pfd => pfd.ForeignData)
                .WithMany(fd => fd.PromotionForeignDatas)
                .HasForeignKey(pfd => pfd.ForeignDataId);

        }
    }
}
