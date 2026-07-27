using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ParapharmacieApp.Models
{
    public class Promotion
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        [Display(Name = "Nom de la promotion")]
        public string Nom { get; set; } = null!;

        [StringLength(500)]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [Required]
        [Display(Name = "Type de réduction")]
        public TypeReduction TypeReduction { get; set; }

        [Required]
        [Column(TypeName = "decimal(10, 2)")]
        [Display(Name = "Valeur de réduction")]
        public decimal Valeur { get; set; }

        [Required]
        [Display(Name = "Date de début")]
        [DataType(DataType.Date)]
        public DateTime DateDebut { get; set; }

        [Required]
        [Display(Name = "Date de fin")]
        [DataType(DataType.Date)]
        public DateTime DateFin { get; set; }

        [Display(Name = "Active")]
        public bool EstActive { get; set; } = true;

        [Display(Name = "Code promo")]
        [StringLength(50)]
        public string? CodePromo { get; set; }

        [Column(TypeName = "decimal(10, 2)")]
        [Display(Name = "Montant minimum d'achat")]
        public decimal? MontantMinimum { get; set; }

        [Display(Name = "Nombre d'utilisations max")]
        public int? NombreUtilisationsMax { get; set; }

        [Display(Name = "Nombre d'utilisations")]
        public int NombreUtilisations { get; set; } = 0;

        [Display(Name = "Date de création")]
        public DateTime DateCreation { get; set; } = DateTime.Now;

        // Navigation - Produits concernés par la promotion
        public virtual ICollection<PromotionProduit> PromotionProduits { get; set; } = new List<PromotionProduit>();

        // Navigation - Catégories concernées par la promotion
        public virtual ICollection<PromotionCategorie> PromotionCategories { get; set; } = new List<PromotionCategorie>();

        // Propriétés calculées
        [NotMapped]
        public bool EstValide => EstActive && DateTime.Now >= DateDebut && DateTime.Now <= DateFin 
            && (NombreUtilisationsMax == null || NombreUtilisations < NombreUtilisationsMax);

        [NotMapped]
        public string StatutTexte
        {
            get
            {
                if (!EstActive) return "Inactive";
                if (DateTime.Now < DateDebut) return "À venir";
                if (DateTime.Now > DateFin) return "Expirée";
                if (NombreUtilisationsMax.HasValue && NombreUtilisations >= NombreUtilisationsMax) return "Épuisée";
                return "Active";
            }
        }
    }

    public enum TypeReduction
    {
        [Display(Name = "Pourcentage")]
        Pourcentage = 0,

        [Display(Name = "Montant fixe")]
        MontantFixe = 1
    }

    // Table de liaison Promotion - Produit
    public class PromotionProduit
    {
        [Key]
        public int Id { get; set; }

        public int PromotionId { get; set; }

        public int ProduitId { get; set; }

        [ForeignKey("PromotionId")]
        public virtual Promotion Promotion { get; set; } = null!;

        [ForeignKey("ProduitId")]
        public virtual Produit Produit { get; set; } = null!;
    }

    // Table de liaison Promotion - Catégorie
    public class PromotionCategorie
    {
        [Key]
        public int Id { get; set; }

        public int PromotionId { get; set; }

        public int CategorieId { get; set; }

        [ForeignKey("PromotionId")]
        public virtual Promotion Promotion { get; set; } = null!;

        [ForeignKey("CategorieId")]
        public virtual Category Categorie { get; set; } = null!;
    }
}
