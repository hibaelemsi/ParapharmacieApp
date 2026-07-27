using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

public partial class PanierItem
{
    [Key]
    public int Id { get; set; }

    public int PanierId { get; set; }

    public int ProduitId { get; set; }

    public int Quantite { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal? PrixUnit { get; set; }

    [ForeignKey("PanierId")]
    [InverseProperty("PanierItems")]
    public virtual Panier Panier { get; set; } = null!;

    [ForeignKey("ProduitId")]
    [InverseProperty("PanierItems")]
    public virtual Produit Produit { get; set; } = null!;
}
