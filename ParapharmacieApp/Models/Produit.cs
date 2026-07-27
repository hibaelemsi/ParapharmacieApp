using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

[Index("Reference", Name = "UQ__Produits__062B9EB859D34EBA", IsUnique = true)]
public partial class Produit
{
    [Key]
    public int Id { get; set; }


    [StringLength(100)]
    public string Nom { get; set; } = null!;

    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(100)]
    public string? Reference { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal Prix { get; set; }

    public int QuantiteEnStock { get; set; }

    [StringLength(255)]
    public string? ImagePath { get; set; }

    public int? CategorieId { get; set; }

    [ForeignKey("CategorieId")]
    [InverseProperty("Produits")]
    public virtual Category? Categorie { get; set; }

    [InverseProperty("Produit")]
    public virtual ICollection<DetailsCommandeClient> DetailsCommandeClients { get; set; } = new List<DetailsCommandeClient>();

    [InverseProperty("Produit")]
    public virtual ICollection<DetailsCommandeFournisseur> DetailsCommandeFournisseurs { get; set; } = new List<DetailsCommandeFournisseur>();

    [InverseProperty("Produit")]
    public virtual ICollection<DetailsVente> DetailsVentes { get; set; } = new List<DetailsVente>();

    [InverseProperty("Produit")]
    public virtual ICollection<PanierItem> PanierItems { get; set; } = new List<PanierItem>();
}
