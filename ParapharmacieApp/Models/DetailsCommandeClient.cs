using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

[Table("DetailsCommandeClient")]
public partial class DetailsCommandeClient
{
    [Key]
    public int Id { get; set; }

    public int CommandeId { get; set; }

    public int ProduitId { get; set; }

    public int Quantite { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal PrixUnit { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal? Remise { get; set; }

    [ForeignKey("CommandeId")]
    [InverseProperty("DetailsCommandeClients")]
    public virtual CommandesClient Commande { get; set; } = null!;

    [ForeignKey("ProduitId")]
    [InverseProperty("DetailsCommandeClients")]
    public virtual Produit Produit { get; set; } = null!;
}
