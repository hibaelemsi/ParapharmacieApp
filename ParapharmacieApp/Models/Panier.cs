using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

[Table("Panier")]
public partial class Panier
{
    [Key]
    public int Id { get; set; }

    public int ClientId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime DateCreation { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal? MontantTotal { get; set; }

    [ForeignKey("ClientId")]
    [InverseProperty("Paniers")]
    public virtual Client Client { get; set; } = null!;

    [InverseProperty("Panier")]
    public virtual ICollection<PanierItem> PanierItems { get; set; } = new List<PanierItem>();
}
