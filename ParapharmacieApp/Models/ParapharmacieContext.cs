using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

public partial class ParapharmacieContext : DbContext
{
    public ParapharmacieContext()
    {
    }

    public ParapharmacieContext(DbContextOptions<ParapharmacieContext> options)
        : base(options)
    {
    }

    // Removed AspNet* DbSets because Identity models are provided by ApplicationDbContext

    public virtual DbSet<Category> Categories { get; set; } = null!;

    public virtual DbSet<Client> Clients { get; set; } = null!;

    public virtual DbSet<CommandesClient> CommandesClients { get; set; } = null!;

    public virtual DbSet<CommandesFournisseur> CommandesFournisseurs { get; set; } = null!;

    public virtual DbSet<DetailsCommandeClient> DetailsCommandeClients { get; set; } = null!;

    public virtual DbSet<DetailsCommandeFournisseur> DetailsCommandeFournisseurs { get; set; } = null!;

    public virtual DbSet<DetailsVente> DetailsVentes { get; set; } = null!;

    public virtual DbSet<Fournisseur> Fournisseurs { get; set; } = null!;

    public virtual DbSet<Livraison> Livraisons { get; set; } = null!;

    public virtual DbSet<PaiementsCommande> PaiementsCommandes { get; set; } = null!;

    public virtual DbSet<Panier> Paniers { get; set; } = null!;

    public virtual DbSet<PanierItem> PanierItems { get; set; } = null!;

    public virtual DbSet<Produit> Produits { get; set; } = null!;

    public virtual DbSet<Vente> Ventes { get; set; } = null!;

    public virtual DbSet<Promotion> Promotions { get; set; } = null!;

    public virtual DbSet<PromotionProduit> PromotionProduits { get; set; } = null!;

    public virtual DbSet<PromotionCategorie> PromotionCategories { get; set; } = null!;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer("Server=DESKTOP-0COUKSQ;Database=ParapharmacieDB;Trusted_Connection=True;TrustServerCertificate=True");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // AspNet* entity configurations removed (Identity handled in ApplicationDbContext)

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Categori__3214EC074B131AA0");
        });

        modelBuilder.Entity<Client>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Clients__3214EC074FD53A63");

            entity.Property(e => e.PointsFidelite).HasDefaultValue(0);
        });

        modelBuilder.Entity<CommandesClient>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Commande__3214EC07AE4F10C4");

            entity.Property(e => e.DateCommande).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Statut).HasDefaultValue("En attente");

            entity.HasOne(d => d.Client).WithMany(p => p.CommandesClients)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CommandesClient_Clients");
        });

        modelBuilder.Entity<CommandesFournisseur>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Commande__3214EC071433B175");

            entity.Property(e => e.DateCommande).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.Statut).HasDefaultValue("En attente");

            entity.HasOne(d => d.Fournisseur).WithMany(p => p.CommandesFournisseurs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CommandesFournisseur_Fournisseurs");
        });

        modelBuilder.Entity<DetailsCommandeClient>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__DetailsC__3214EC072104D8F0");

            entity.Property(e => e.Remise).HasDefaultValue(0m);

            entity.HasOne(d => d.Commande).WithMany(p => p.DetailsCommandeClients)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetailsCommandeClient_Commandes");

            entity.HasOne(d => d.Produit).WithMany(p => p.DetailsCommandeClients)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetailsCommandeClient_Produits");
        });

        modelBuilder.Entity<DetailsCommandeFournisseur>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__DetailsC__3214EC07C9CDEDEA");

            entity.HasOne(d => d.Commande).WithMany(p => p.DetailsCommandeFournisseurs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DCF_Commandes");

            entity.HasOne(d => d.Produit).WithMany(p => p.DetailsCommandeFournisseurs)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DCF_Produits");
        });

        modelBuilder.Entity<DetailsVente>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__DetailsV__3214EC0747103F5A");

            entity.Property(e => e.Remise).HasDefaultValue(0m);

            entity.HasOne(d => d.Produit).WithMany(p => p.DetailsVentes)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetailsVente_Produits");

            entity.HasOne(d => d.Vente).WithMany(p => p.DetailsVentes)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DetailsVente_Ventes");
        });

        modelBuilder.Entity<Fournisseur>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Fourniss__3214EC071BD006A8");
        });

        modelBuilder.Entity<Livraison>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Livraiso__3214EC07232F13FA");

            entity.Property(e => e.StatutLivraison).HasDefaultValue("En préparation");

            entity.HasOne(d => d.Commande).WithMany(p => p.Livraisons)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Livraison_Commandes");
        });

        modelBuilder.Entity<PaiementsCommande>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Paiement__3214EC07F7852097");

            entity.Property(e => e.DatePaiement).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Commande).WithMany(p => p.PaiementsCommandes)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PaiementsCommande_Commandes");
        });

        modelBuilder.Entity<Panier>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Panier__3214EC070124B35A");

            entity.Property(e => e.DateCreation).HasDefaultValueSql("(getdate())");
            entity.Property(e => e.MontantTotal).HasDefaultValue(0m);

            entity.HasOne(d => d.Client).WithMany(p => p.Paniers)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Panier_Clients");
        });

        modelBuilder.Entity<PanierItem>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__PanierIt__3214EC07FEC989D8");

            entity.Property(e => e.Quantite).HasDefaultValue(1);

            entity.HasOne(d => d.Panier).WithMany(p => p.PanierItems)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PanierItems_Panier");

            entity.HasOne(d => d.Produit).WithMany(p => p.PanierItems)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PanierItems_Produits");
        });

        modelBuilder.Entity<Produit>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Produits__3214EC07104DC022");

            entity.HasOne(d => d.Categorie).WithMany(p => p.Produits).HasConstraintName("FK_Produits_Categories");
        });

        modelBuilder.Entity<Vente>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Ventes__3214EC070A1C9A07");

            entity.Property(e => e.DateVente).HasDefaultValueSql("(getdate())");

            entity.HasOne(d => d.Client).WithMany(p => p.Ventes).HasConstraintName("FK_Ventes_Clients");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
