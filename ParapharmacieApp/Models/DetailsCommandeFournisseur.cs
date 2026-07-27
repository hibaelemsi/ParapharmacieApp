using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

[Table("DetailsCommandeFournisseur")]
public partial class DetailsCommandeFournisseur
{
    [Key]
    public int Id { get; set; }

    public int CommandeId { get; set; }

    public int ProduitId { get; set; }

    public int QuantiteCommandee { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal PrixAchat { get; set; }

    [ForeignKey("CommandeId")]
    [InverseProperty("DetailsCommandeFournisseurs")]
    public virtual CommandesFournisseur Commande { get; set; } = null!;

    [ForeignKey("ProduitId")]
    [InverseProperty("DetailsCommandeFournisseurs")]
    public virtual Produit Produit { get; set; } = null!;
}
