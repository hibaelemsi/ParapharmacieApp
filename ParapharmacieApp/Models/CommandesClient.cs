using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

[Table("CommandesClient")]
public partial class CommandesClient
{
    [Key]
    public int Id { get; set; }

    public int ClientId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime DateCommande { get; set; }

    [StringLength(50)]
    public string Statut { get; set; } = null!;

    [Column(TypeName = "decimal(10, 2)")]
    public decimal MontantTotal { get; set; }

    [ForeignKey("ClientId")]
    [InverseProperty("CommandesClients")]
    public virtual Client Client { get; set; } = null!;

    [InverseProperty("Commande")]
    public virtual ICollection<DetailsCommandeClient> DetailsCommandeClients { get; set; } = new List<DetailsCommandeClient>();

    [InverseProperty("Commande")]
    public virtual ICollection<Livraison> Livraisons { get; set; } = new List<Livraison>();

    [InverseProperty("Commande")]
    public virtual ICollection<PaiementsCommande> PaiementsCommandes { get; set; } = new List<PaiementsCommande>();
}
