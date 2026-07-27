using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

[Table("DetailsVente")]
public partial class DetailsVente
{
    [Key]
    public int Id { get; set; }

    public int VenteId { get; set; }

    public int ProduitId { get; set; }

    public int Quantite { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal PrixUnitaire { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal? Remise { get; set; }

    [ForeignKey("ProduitId")]
    [InverseProperty("DetailsVentes")]
    public virtual Produit Produit { get; set; } = null!;

    [ForeignKey("VenteId")]
    [InverseProperty("DetailsVentes")]
    public virtual Vente Vente { get; set; } = null!;
}
