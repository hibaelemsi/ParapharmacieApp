using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

[Table("PaiementsCommande")]
public partial class PaiementsCommande
{
    [Key]
    public int Id { get; set; }

    public int CommandeId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime DatePaiement { get; set; }

    [Column(TypeName = "decimal(10, 2)")]
    public decimal Montant { get; set; }

    [StringLength(50)]
    public string ModePaiement { get; set; } = null!;

    [ForeignKey("CommandeId")]
    [InverseProperty("PaiementsCommandes")]
    public virtual CommandesClient Commande { get; set; } = null!;
}
