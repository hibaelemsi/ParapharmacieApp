using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace ParapharmacieApp.Models;

[Table("CommandesFournisseur")]
public partial class CommandesFournisseur
{
    [Key]
    public int Id { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime DateCommande { get; set; }

    public int FournisseurId { get; set; }

    [StringLength(50)]
    public string Statut { get; set; } = null!;

    [InverseProperty("Commande")]
    public virtual ICollection<DetailsCommandeFournisseur> DetailsCommandeFournisseurs { get; set; } = new List<DetailsCommandeFournisseur>();

    [ForeignKey("FournisseurId")]
    [InverseProperty("CommandesFournisseurs")]
    public virtual Fournisseur Fournisseur { get; set; } = null!;
}
